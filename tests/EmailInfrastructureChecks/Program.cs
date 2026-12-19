using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Dapper;
using EmailInfrastructureChecks;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Yerbul.Application.Email;
using Yerbul.Domain.Email;
using Yerbul.Infrastructure.Data;
using Yerbul.Infrastructure.Email;
using Yerbul.Web.Services.Email;

// Execution Phase 3 — transactional email infrastructure checks.
//
//   dotnet run --project tests/EmailInfrastructureChecks -c Release [-- --require-db --require-mailpit]
//
// Environment:
//   EMAIL_TEST_CONNECTION  SQL connection string; database name MUST start with
//                          YerbulDB_IntegrationTest_ (otherwise refused).
//   MAILPIT_SMTP_HOST/PORT default 127.0.0.1 / 1025
//   MAILPIT_API            default http://127.0.0.1:8025
// Only synthetic *.test recipients are used. Nothing leaves the machine.

// Publish verification mode: loads Yerbul.Application.dll from a publish folder
// in an isolated load context and checks the embedded email resources.
var publishedIndex = Array.IndexOf(args, "--verify-published");
if (publishedIndex >= 0) {
    var dir = Path.GetFullPath(args[publishedIndex + 1]);
    var dll = Path.Combine(dir, "Yerbul.Application.dll");
    if (!File.Exists(dll)) { Console.WriteLine("FAIL published Yerbul.Application.dll not found in " + dir); return 1; }
    var alc = new System.Runtime.Loader.AssemblyLoadContext("published-check", isCollectible: true);
    var assembly = alc.LoadFromAssemblyPath(dll);
    var names = assembly.GetManifestResourceNames().Where(n => n.StartsWith("Yerbul.Application.Email.Templates.")).OrderBy(n => n).ToList();
    var required = new[] { "layout.html", "layout.txt", "Localization.tr.json", "Localization.en.json", "Localization.ar.json", "Assets.yerbulgo-logo-email.png" };
    var missingResources = required.Where(r => !names.Any(n => n.EndsWith(r, StringComparison.Ordinal))).ToList();
    foreach (var n in names) {
        using var s = assembly.GetManifestResourceStream(n)!;
        Console.WriteLine($"  {n} ({s.Length} bytes)");
    }
    alc.Unload();
    Console.WriteLine(missingResources.Count == 0
        ? $"PASS published application contains {names.Count} embedded email resources"
        : "FAIL published application misses: " + string.Join(", ", missingResources));
    return missingResources.Count == 0 ? 0 : 1;
}

var requireDb = args.Contains("--require-db");
var requireMailpit = args.Contains("--require-mailpit");
int passed = 0, failures = 0, skipped = 0;
void Check(string name, bool condition, string? detail = null) {
    if (condition) { passed++; Console.WriteLine("PASS " + name); }
    else { failures++; Console.WriteLine("FAIL " + name + (detail is null ? "" : " -- " + detail)); }
}
void Skip(string name, string reason) { skipped++; Console.WriteLine($"SKIP {name} -- {reason}"); }
async Task CheckAsync(string name, Func<Task<(bool ok, string? detail)>> body) {
    try { var (ok, detail) = await body(); Check(name, ok, detail); }
    catch (Exception ex) { Check(name, false, ex.GetType().Name + ": " + ex.Message); }
}
bool Throws<T>(Action action, out string message) where T : Exception {
    try { action(); message = "no exception"; return false; }
    catch (T ex) { message = ex.Message; return true; }
}

const string Sentinel = "Sentinel-Secret-Value-9f2c"; // must never appear in logs or stored errors
const string BaseUrl = "http://localhost:5722";
var smtpHost = Environment.GetEnvironmentVariable("MAILPIT_SMTP_HOST") ?? "127.0.0.1";
var smtpPort = int.TryParse(Environment.GetEnvironmentVariable("MAILPIT_SMTP_PORT"), out var sp) ? sp : 1025;
var mailpitApi = Environment.GetEnvironmentVariable("MAILPIT_API") ?? "http://127.0.0.1:8025";
var runId = DateTime.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture) + "-" + Guid.NewGuid().ToString("N")[..6];

EmailOptions MakeOptions(Action<EmailOptions>? change = null) {
    var o = new EmailOptions {
        Enabled = true, Provider = EmailProvider.Mailpit, Host = smtpHost, Port = smtpPort,
        SenderName = "YerBulGo Test", SenderAddress = "no-reply@yerbulgo.test", PublicBaseUrl = BaseUrl,
        Security = EmailTransportSecurity.None, ConnectionTimeoutSeconds = 3, MaxRetryCount = 3,
        RetryDelaySeconds = 30, MaxRetryDelaySeconds = 600, DefaultLanguage = "tr",
        Outbox = new EmailOutboxOptions { BatchSize = 10, PollIntervalSeconds = 1, LeaseSeconds = 120, RetentionDays = 30 }
    };
    change?.Invoke(o);
    return o;
}
var logs = new CapturingLoggerProvider();
var loggerFactory = LoggerFactory.Create(b => b.AddProvider(logs).SetMinimumLevel(LogLevel.Trace));
var protector = new DataProtectionSensitivePayloadProtector(new EphemeralDataProtectionProvider());
EmailTemplateRenderer Renderer(EmailOptions o) => new(new StaticOptions(o));
SmtpEmailService Smtp(EmailOptions o) => new(new StaticOptions(o), loggerFactory.CreateLogger<SmtpEmailService>());
string Iso(DateTime d) => d.ToString("O", CultureInfo.InvariantCulture);

Dictionary<string, string?> SampleParameters(EmailTemplateKind kind) {
    var p = new Dictionary<string, string?> { [EmailTemplateCatalog.CustomerName] = "Ayşe Örnek" };
    switch (kind) {
        case EmailTemplateKind.EmailVerification or EmailTemplateKind.PasswordReset:
            p[EmailTemplateCatalog.ActionUrl] = BaseUrl + "/verify?sample=1"; p[EmailTemplateCatalog.ExpirationMinutes] = "60"; break;
        case EmailTemplateKind.EmailChangeVerification:
            p[EmailTemplateCatalog.ActionUrl] = BaseUrl + "/verify?sample=1"; p[EmailTemplateCatalog.ExpirationMinutes] = "60";
            p[EmailTemplateCatalog.NewEmail] = "new@yerbulgo.test"; break;
        case EmailTemplateKind.PasswordChanged: p[EmailTemplateCatalog.ChangedAt] = Iso(DateTime.UtcNow); break;
        case EmailTemplateKind.EmailChanged:
            p[EmailTemplateCatalog.NewEmail] = "new@yerbulgo.test"; p[EmailTemplateCatalog.ChangedAt] = Iso(DateTime.UtcNow); break;
        case EmailTemplateKind.BusinessRegistrationReceived:
            p[EmailTemplateCatalog.BusinessName] = "Çınaraltı Kahve"; p[EmailTemplateCatalog.ApplicationDate] = Iso(DateTime.UtcNow); break;
        case EmailTemplateKind.BusinessApproved: p[EmailTemplateCatalog.BusinessName] = "Çınaraltı Kahve"; break;
        case EmailTemplateKind.BusinessRejected:
            p[EmailTemplateCatalog.BusinessName] = "Çınaraltı Kahve"; p[EmailTemplateCatalog.RejectionReason] = "Adres eksik.\nBina no ekleyin."; break;
        case EmailTemplateKind.BusinessSuspended:
            p[EmailTemplateCatalog.BusinessName] = "Çınaraltı Kahve"; p[EmailTemplateCatalog.SuspensionReason] = "Bildirim alındı."; break;
        case EmailTemplateKind.PremiumActivated or EmailTemplateKind.PremiumExpiring or EmailTemplateKind.PremiumExpired:
            p[EmailTemplateCatalog.SubscriptionEndDate] = Iso(DateTime.UtcNow.AddDays(30)); break;
    }
    return p;
}

Console.WriteLine("== Offline: templates, localization, encoding ==");
var renderer = Renderer(MakeOptions());
{
    var names = EmailTemplateRenderer.EmbeddedResourceNames;
    var expected = new[] { "layout.html", "layout.txt", "Localization.tr.json", "Localization.en.json", "Localization.ar.json", "Assets.yerbulgo-logo-email.png" };
    var missing = expected.Where(e => !names.Any(n => n.EndsWith(e, StringComparison.Ordinal))).ToList();
    Check("Embedded template resources present (layouts, 3 languages, logo)", missing.Count == 0, string.Join(",", missing));
}
{
    var expectedTr = new Dictionary<EmailTemplateKind, string> {
        [EmailTemplateKind.WelcomeEmail] = "YerBulGo'ya Hoş Geldin!",
        [EmailTemplateKind.EmailVerification] = "E-posta Adresini Doğrula",
        [EmailTemplateKind.PasswordReset] = "Şifreni Sıfırla",
        [EmailTemplateKind.PasswordChanged] = "Şifren Başarıyla Değiştirildi",
        [EmailTemplateKind.EmailChangeVerification] = "Yeni E-posta Adresini Doğrula",
        [EmailTemplateKind.BusinessRegistrationReceived] = "İşletme Başvurunu Aldık",
        [EmailTemplateKind.BusinessApproved] = "İşletmen YerBulGo'da Yayında!",
        [EmailTemplateKind.BusinessRejected] = "İşletme Başvurun Hakkında",
        [EmailTemplateKind.BusinessSuspended] = "İşletme Hesabın Hakkında Bilgilendirme",
        [EmailTemplateKind.PremiumActivated] = "Premium Avantajların Başladı!",
        [EmailTemplateKind.PremiumExpiring] = "Premium Üyeliğin Yakında Sona Eriyor",
        [EmailTemplateKind.PremiumExpired] = "Premium Üyeliğin Sona Erdi",
        [EmailTemplateKind.EmailChanged] = "E-posta Adresin Değiştirildi"
    };
    var problems = new List<string>();
    var rendered = 0;
    foreach (var kind in Enum.GetValues<EmailTemplateKind>())
        foreach (var lang in EmailTemplateCatalog.SupportedLanguages) {
            try {
                var r = renderer.Render(kind, lang, SampleParameters(kind));
                rendered++;
                if (lang == "tr" && r.Subject != expectedTr[kind]) problems.Add($"{kind}/tr subject '{r.Subject}'");
                if (r.Language != lang) problems.Add($"{kind}/{lang} language {r.Language}");
                if (!r.HtmlBody.Contains($"lang=\"{lang}\"")) problems.Add($"{kind}/{lang} lang attr");
                if (r.HtmlBody.Contains("<script", StringComparison.OrdinalIgnoreCase)) problems.Add($"{kind}/{lang} script");
                if (r.HtmlBody.Contains("src=\"http://localhost", StringComparison.OrdinalIgnoreCase)) problems.Add($"{kind}/{lang} localhost image");
                if (!r.HtmlBody.Contains("cid:" + EmailTemplateRenderer.LogoContentId) || r.InlineResources.Count != 1) problems.Add($"{kind}/{lang} logo");
                if (string.IsNullOrWhiteSpace(r.TextBody) || r.TextBody.Contains('<')) problems.Add($"{kind}/{lang} text body");
                if (!r.TextBody.Contains("Ayşe Örnek")) problems.Add($"{kind}/{lang} text missing name");
                if (r.HtmlBody.Contains("<img") && !r.HtmlBody.Contains("alt=\"YerBulGo\"")) problems.Add($"{kind}/{lang} logo alt");
            } catch (Exception ex) { problems.Add($"{kind}/{lang}: {ex.Message}"); }
        }
    var expectedRenders = Enum.GetValues<EmailTemplateKind>().Length * EmailTemplateCatalog.SupportedLanguages.Count;
    Check($"All {Enum.GetValues<EmailTemplateKind>().Length} templates render in tr/en/ar ({expectedRenders}) with HTML + plain text", rendered == expectedRenders && problems.Count == 0, string.Join("; ", problems));
    var sameAsTr = Enum.GetValues<EmailTemplateKind>().Where(k =>
        renderer.Render(k, "en", SampleParameters(k)).Subject == expectedTr[k] ||
        renderer.Render(k, "ar", SampleParameters(k)).Subject == expectedTr[k]).ToList();
    Check("English and Arabic subjects are localized (differ from Turkish)", sameAsTr.Count == 0, string.Join(",", sameAsTr));
}
{
    var r = renderer.Render(EmailTemplateKind.PasswordReset, "ar", SampleParameters(EmailTemplateKind.PasswordReset));
    var arChecks = new Dictionary<string, bool> {
        ["dir"] = r.HtmlBody.Contains("dir=\"rtl\""), ["align"] = r.HtmlBody.Contains("text-align:right"),
        ["bdi"] = r.HtmlBody.Contains("<bdi>Ayşe Örnek</bdi>"),
        ["ltrLink"] = r.HtmlBody.Contains("<span dir=\"ltr\">" + BaseUrl + "/verify?sample=1</span>"),
        ["subject"] = r.Subject == "إعادة تعيين كلمة المرور" };
    Check("Arabic: dir=rtl, right alignment, bdi-wrapped values, LTR link span", arChecks.Values.All(v => v),
        string.Join(",", arChecks.Where(c => !c.Value).Select(c => c.Key)));
    var tr = renderer.Render(EmailTemplateKind.PasswordReset, "tr", SampleParameters(EmailTemplateKind.PasswordReset));
    Check("Turkish: dir=ltr and Turkish characters preserved", tr.HtmlBody.Contains("dir=\"ltr\"") &&
        tr.HtmlBody.Contains("Şifreni sıfırla") && tr.TextBody.Contains("Şifremi Sıfırla"));
}
{
    var p = SampleParameters(EmailTemplateKind.BusinessRejected);
    p[EmailTemplateCatalog.CustomerName] = "<script>alert('x')</script> & \"Tırnak\"";
    p[EmailTemplateCatalog.BusinessName] = "<img src=x onerror=alert(1)>";
    var r = renderer.Render(EmailTemplateKind.BusinessRejected, "tr", p);
    Check("User-controlled values are HTML-encoded",
        !r.HtmlBody.Contains("<script>") && !r.HtmlBody.Contains("<img src=x") &&
        r.HtmlBody.Contains("&lt;script&gt;") && r.HtmlBody.Contains("&amp; &quot;Tırnak&quot;"));
    Check("Multi-line reason keeps line breaks (<br> in HTML, newline in text)",
        r.HtmlBody.Contains("Adres eksik.<br>Bina no ekleyin.") && r.TextBody.Contains("Adres eksik.\nBina no ekleyin."));
}
{
    var ok1 = Throws<EmailTemplateException>(() => renderer.Render(EmailTemplateKind.BusinessApproved, "tr", new Dictionary<string, string?>()), out var m1);
    Check("Missing required variable throws EmailTemplateException", ok1 && m1.Contains("BusinessName"), m1);
    var ok2 = Throws<EmailTemplateException>(() => renderer.Render(EmailTemplateKind.WelcomeEmail, "tr", new Dictionary<string, string?> { ["Token"] = "x" }), out var m2);
    Check("Unknown variable is rejected", ok2, m2);
    var bad = SampleParameters(EmailTemplateKind.PasswordReset); bad[EmailTemplateCatalog.ActionUrl] = "https://evil.example/reset";
    var ok3 = Throws<EmailTemplateException>(() => renderer.Render(EmailTemplateKind.PasswordReset, "tr", bad), out var m3);
    Check("ActionUrl outside Email:PublicBaseUrl is rejected", ok3, m3);
    var badDate = SampleParameters(EmailTemplateKind.PremiumExpired); badDate[EmailTemplateCatalog.SubscriptionEndDate] = "yarın";
    Check("Invalid date variable is rejected", Throws<EmailTemplateException>(() => renderer.Render(EmailTemplateKind.PremiumExpired, "tr", badDate), out _));
    var badMinutes = SampleParameters(EmailTemplateKind.PasswordReset); badMinutes[EmailTemplateCatalog.ExpirationMinutes] = "-5";
    Check("Invalid expiration minutes rejected", Throws<EmailTemplateException>(() => renderer.Render(EmailTemplateKind.PasswordReset, "tr", badMinutes), out _));
}
{
    Check("Language fallback: unsupported 'de' -> default 'tr'; 'ar-SA' -> 'ar'; null -> 'tr'",
        renderer.Render(EmailTemplateKind.WelcomeEmail, "de", new Dictionary<string, string?>()).Language == "tr" &&
        renderer.Render(EmailTemplateKind.WelcomeEmail, "ar-SA", new Dictionary<string, string?>()).Language == "ar" &&
        renderer.Render(EmailTemplateKind.WelcomeEmail, null, new Dictionary<string, string?>()).Language == "tr");
    var anon = renderer.Render(EmailTemplateKind.WelcomeEmail, "en", new Dictionary<string, string?>());
    Check("Missing optional CustomerName uses neutral greeting", anon.TextBody.Contains("Hi,") && !anon.TextBody.Contains("{{"));
    var publicLogo = Renderer(MakeOptions(o => o.LogoUrl = "https://cdn.yerbulgo.example/logo.png"))
        .Render(EmailTemplateKind.WelcomeEmail, "tr", new Dictionary<string, string?>());
    Check("Configured HTTPS LogoUrl replaces the embedded logo", publicLogo.InlineResources.Count == 0 &&
        publicLogo.HtmlBody.Contains("src=\"https://cdn.yerbulgo.example/logo.png\""));
    var date = renderer.Render(EmailTemplateKind.PremiumActivated, "tr", new Dictionary<string, string?> {
        [EmailTemplateCatalog.SubscriptionEndDate] = "2026-12-31T22:30:00Z" });
    Check("Dates are formatted in Turkey time per language", date.TextBody.Contains("1 Ocak 2027"), date.TextBody);
    var noSupport = renderer.Render(EmailTemplateKind.WelcomeEmail, "tr", new Dictionary<string, string?>());
    var withSupport = Renderer(MakeOptions(o => o.SupportAddress = "support@yerbulgo.test")).Render(EmailTemplateKind.WelcomeEmail, "tr", new Dictionary<string, string?>());
    Check("Support contact shown only when configured", !noSupport.TextBody.Contains("Yardım için") &&
        withSupport.HtmlBody.Contains("mailto:support@yerbulgo.test"));
}

Console.WriteLine("== Offline: configuration validation ==");
{
    bool Valid(EmailOptions o, bool prod = false) => EmailOptionsValidation.Validate(o, prod).Count == 0;
    Check("Disabled email with empty settings is valid", Valid(new EmailOptions()));
    Check("Enabled Mailpit (loopback) is valid", Valid(MakeOptions()));
    Check("Enabled with Provider=Disabled is invalid", !Valid(MakeOptions(o => o.Provider = EmailProvider.Disabled)));
    Check("Mailpit with non-loopback host is invalid", !Valid(MakeOptions(o => o.Host = "smtp.example.org")));
    Check("Mailpit with a Compose service name is valid", Valid(MakeOptions(o => o.Host = "mailpit")));
    Check("Mailpit with a public IP is invalid", !Valid(MakeOptions(o => o.Host = "203.0.113.10")));
    Check("Mailpit in production is invalid", !Valid(MakeOptions(o => o.PublicBaseUrl = "https://yerbulgo.example"), prod: true));
    var brevo = MakeOptions(o => {
        o.Provider = EmailProvider.Brevo; o.Host = "smtp-relay.brevo.com"; o.Port = 587;
        o.Security = EmailTransportSecurity.StartTls; o.Username = "synthetic-user"; o.Password = Sentinel;
        o.PublicBaseUrl = "https://yerbulgo.example";
    });
    Check("Brevo with credentials + STARTTLS + https base URL is valid in production", Valid(brevo, prod: true),
        string.Join(" | ", EmailOptionsValidation.Validate(brevo, true)));
    var noCreds = MakeOptions(o => { o.Provider = EmailProvider.Brevo; o.Host = "smtp-relay.brevo.com"; o.Security = EmailTransportSecurity.StartTls; });
    Check("Brevo without credentials is invalid", !Valid(noCreds));
    var plain = MakeOptions(o => { o.Provider = EmailProvider.Brevo; o.Host = "smtp-relay.brevo.com"; o.Username = "u"; o.Password = Sentinel; });
    var plainErrors = EmailOptionsValidation.Validate(plain, false);
    Check("Brevo without TLS is invalid and errors never echo the password",
        plainErrors.Count > 0 && plainErrors.All(e => !e.Contains(Sentinel)));
    Check("Invalid sender address is invalid", !Valid(MakeOptions(o => o.SenderAddress = "not an address")));
    Check("Production requires https PublicBaseUrl", !Valid(brevo.With(o => o.PublicBaseUrl = "http://yerbulgo.example"), prod: true));
    Check("Lease shorter than BatchSize x timeout x 3 is invalid", !Valid(MakeOptions(o => o.Outbox.LeaseSeconds = 30)));
    Check("Recipient validation rejects header injection and malformed input",
        !EmailAddressRules.IsValid("a@b.test\r\nBcc: x@y.test") && !EmailAddressRules.IsValid("a b@c.test") &&
        !EmailAddressRules.IsValid("no-at-sign") && !EmailAddressRules.IsValid("x@localhost") && EmailAddressRules.IsValid("ayse.ornek@yerbulgo.test"));
    Check("Masked recipient in logs", EmailAddressRules.Mask("ayse@yerbulgo.test") == "ay***@yerbulgo.test");
}
{
    var invalid = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> {
        ["Email:Enabled"] = "true", ["Email:Provider"] = "Brevo", ["Email:Host"] = "smtp-relay.brevo.com",
        ["Email:SenderAddress"] = "no-reply@yerbulgo.test", ["Email:PublicBaseUrl"] = BaseUrl, ["Email:Password"] = Sentinel }).Build();
    var services = new ServiceCollection().AddLogging().AddSingleton<IHostEnvironment>(new TestHostEnvironment("Production"))
        .AddSingleton<IDbConnectionFactory>(new DbConnectionFactory("Server=invalid"));
    services.AddDataProtection();
    services.AddYerbulEmail(invalid);
    using var provider = services.BuildServiceProvider();
    var startupFails = Throws<OptionsValidationException>(() => _ = provider.GetRequiredService<IOptions<EmailOptions>>().Value, out var msg);
    Check("Startup validation: enabled + invalid configuration fails fast without leaking secrets", startupFails && !msg.Contains(Sentinel), msg);
    Check("Startup: enabled email registers the outbox worker",
        services.Any(s => s.ImplementationType == typeof(EmailOutboxWorker)));

    var disabledServices = new ServiceCollection().AddLogging().AddSingleton<IHostEnvironment>(new TestHostEnvironment("Production"))
        .AddSingleton<IDbConnectionFactory>(new DbConnectionFactory("Server=invalid"));
    disabledServices.AddDataProtection();
    disabledServices.AddYerbulEmail(new ConfigurationBuilder().Build());
    using var disabledProvider = disabledServices.BuildServiceProvider();
    Check("Startup: disabled email validates, registers no worker, services resolve",
        !disabledProvider.GetRequiredService<IOptions<EmailOptions>>().Value.IsDeliveryEnabled &&
        !disabledServices.Any(s => s.ImplementationType == typeof(EmailOutboxWorker)) &&
        disabledProvider.CreateScope().ServiceProvider.GetRequiredService<TransactionalEmailNotifier>() is not null);
    var notifier = disabledProvider.CreateScope().ServiceProvider.GetRequiredService<TransactionalEmailNotifier>();
    await CheckAsync("Disabled email: notifier is a silent no-op (no SQL, no exception)", async () => {
        await notifier.NotifyWelcomeAsync(1); // the DB factory points at an invalid server; any SQL would fail and log
        return (!logs.All.Contains("Queuing the"), null);
    });
}

Console.WriteLine("== Offline: retry policy, outbox validation, protection ==");
{
    var delays = Enumerable.Range(1, 8).Select(a => (int)EmailRetryPolicy.DelayAfterAttempt(a, 60, 3600).TotalSeconds).ToArray();
    Check("Retry delays grow exponentially and are capped (60,120,240,480,960,1920,3600,3600)",
        delays.SequenceEqual(new[] { 60, 120, 240, 480, 960, 1920, 3600, 3600 }), string.Join(",", delays));
}
{
    var repo = new RecordingOutboxRepository();
    var disabledSvc = new EmailOutboxService(repo, protector, new StaticOptions(new EmailOptions()), NullLogger<EmailOutboxService>.Instance);
    var res = await disabledSvc.EnqueueAsync(new EmailEnqueueRequest { Template = EmailTemplateKind.WelcomeEmail, RecipientAddress = "a@yerbulgo.test" }, default);
    Check("Disabled provider: enqueue reports Disabled (never success) and stores nothing",
        res.Status == EmailEnqueueStatus.Disabled && repo.Inserted.Count == 0);

    var svc = new EmailOutboxService(repo, protector, new StaticOptions(MakeOptions()), NullLogger<EmailOutboxService>.Instance);
    var invalidRecipient = await svc.EnqueueAsync(new EmailEnqueueRequest { Template = EmailTemplateKind.WelcomeEmail, RecipientAddress = "bad address" }, default);
    Check("Invalid recipient format is rejected at enqueue", invalidRecipient.Status == EmailEnqueueStatus.Rejected && repo.Inserted.Count == 0);
    var plainUrl = await svc.EnqueueAsync(new EmailEnqueueRequest {
        Template = EmailTemplateKind.PasswordReset, RecipientAddress = "a@yerbulgo.test", ExpiresAtUtc = DateTime.UtcNow.AddMinutes(30),
        Parameters = new Dictionary<string, string?> { [EmailTemplateCatalog.ActionUrl] = BaseUrl + "/reset?token=abc", [EmailTemplateCatalog.ExpirationMinutes] = "30" } }, default);
    Check("Sensitive ActionUrl in plain parameters is rejected", plainUrl.Status == EmailEnqueueStatus.Rejected && repo.Inserted.Count == 0, plainUrl.Error);
    var noExpiry = await svc.EnqueueAsync(new EmailEnqueueRequest {
        Template = EmailTemplateKind.PasswordReset, RecipientAddress = "a@yerbulgo.test",
        Parameters = new Dictionary<string, string?> { [EmailTemplateCatalog.ExpirationMinutes] = "30" },
        SensitiveParameters = new Dictionary<string, string?> { [EmailTemplateCatalog.ActionUrl] = BaseUrl + "/reset?token=abc" } }, default);
    Check("Authentication message without expiry is rejected", noExpiry.Status == EmailEnqueueStatus.Rejected);
    var tooLong = await svc.EnqueueAsync(new EmailEnqueueRequest {
        Template = EmailTemplateKind.PasswordReset, RecipientAddress = "a@yerbulgo.test", ExpiresAtUtc = DateTime.UtcNow.AddDays(5),
        Parameters = new Dictionary<string, string?> { [EmailTemplateCatalog.ExpirationMinutes] = "30" },
        SensitiveParameters = new Dictionary<string, string?> { [EmailTemplateCatalog.ActionUrl] = BaseUrl + "/reset?token=abc" } }, default);
    Check("Authentication message living longer than MaxSensitiveLifetimeMinutes is rejected", tooLong.Status == EmailEnqueueStatus.Rejected);
    var good = await svc.EnqueueAsync(new EmailEnqueueRequest {
        Template = EmailTemplateKind.PasswordReset, RecipientAddress = "a@yerbulgo.test", ExpiresAtUtc = DateTime.UtcNow.AddMinutes(30),
        Parameters = new Dictionary<string, string?> { [EmailTemplateCatalog.ExpirationMinutes] = "30" },
        SensitiveParameters = new Dictionary<string, string?> { [EmailTemplateCatalog.ActionUrl] = BaseUrl + "/reset?token=SECRET-TOKEN-123" } }, default);
    var stored = repo.Inserted.SingleOrDefault();
    Check("Accepted auth message stores the link only encrypted (no token in plain payload or protected text)",
        good.Status == EmailEnqueueStatus.Enqueued && stored is not null && stored.ProtectedPayload is not null &&
        !stored.PayloadJson.Contains("SECRET-TOKEN") && !stored.ProtectedPayload.Contains("SECRET-TOKEN") && stored.ExpiresAtUtc is not null);
}
{
    var value = protector.Protect("{\"ActionUrl\":\"x\"}", DateTimeOffset.UtcNow.AddMinutes(5));
    var expired = protector.Protect("{}", DateTimeOffset.UtcNow.AddSeconds(-1));
    Check("Protected payload round-trips; expired or tampered payloads are refused",
        protector.TryUnprotect(value, out var plain) && plain.Contains("ActionUrl") &&
        !protector.TryUnprotect(expired, out _) && !protector.TryUnprotect(value[..^4] + "AAAA", out _));
    var otherKeyRing = new DataProtectionSensitivePayloadProtector(new EphemeralDataProtectionProvider());
    Check("Payload from a lost/different key ring cannot be read", !otherKeyRing.TryUnprotect(value, out _));
}

Console.WriteLine("== Offline: SMTP failure handling ==");
EmailMessage TestMessage(string to, string subject = "Test") => new() {
    ToAddress = to, Subject = subject, HtmlBody = "<p>Test</p>", TextBody = "Test", TemplateKey = "Test"
};
await CheckAsync("Disabled provider: SmtpEmailService returns Disabled, not Accepted", async () => {
    var r = await Smtp(new EmailOptions()).SendAsync(TestMessage("a@yerbulgo.test"), default);
    return (r.Status == EmailSendStatus.Disabled && !r.IsAccepted, r.Status.ToString());
});
await CheckAsync("Invalid recipient: SmtpEmailService returns PermanentFailure", async () => {
    var r = await Smtp(MakeOptions()).SendAsync(TestMessage("not-an-address"), default);
    return (r.Status == EmailSendStatus.PermanentFailure, r.Status.ToString());
});
await CheckAsync("Mailpit unavailable (closed port): TransientFailure, no secret in logs or error", async () => {
    var before = logs.Lines.Count;
    var sw = Stopwatch.StartNew();
    var r = await Smtp(MakeOptions(o => { o.Port = Net.ClosedPort(); o.Username = "synthetic"; o.Password = Sentinel; }))
        .SendAsync(TestMessage("a@yerbulgo.test"), default);
    return (r.Status == EmailSendStatus.TransientFailure && sw.Elapsed < TimeSpan.FromSeconds(10) &&
            !logs.All.Contains(Sentinel) && !(r.Error ?? "").Contains(Sentinel), $"{r.Status} {r.Error} {sw.Elapsed}");
});
await CheckAsync("SMTP connection timeout (silent server): TransientFailure within bounded time", async () => {
    using var silent = new SilentSmtpServer();
    var sw = Stopwatch.StartNew();
    var r = await Smtp(MakeOptions(o => { o.Port = silent.Port; o.ConnectionTimeoutSeconds = 2; })).SendAsync(TestMessage("a@yerbulgo.test"), default);
    return (r.Status == EmailSendStatus.TransientFailure && (r.Error ?? "").Contains("timed out") && sw.Elapsed < TimeSpan.FromSeconds(9),
        $"{r.Status} {r.Error} {sw.Elapsed}");
});
await CheckAsync("Cancellation during send (shutdown) propagates OperationCanceledException", async () => {
    using var silent = new SilentSmtpServer();
    using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(400));
    try {
        await Smtp(MakeOptions(o => { o.Port = silent.Port; o.ConnectionTimeoutSeconds = 30; })).SendAsync(TestMessage("a@yerbulgo.test"), cts.Token);
        return (false, "no exception");
    } catch (OperationCanceledException) { return (true, null); }
});

// ---------------------------------------------------------------------------
// SQL Server outbox checks (isolated integration database only)
// ---------------------------------------------------------------------------
var connectionString = Environment.GetEnvironmentVariable("EMAIL_TEST_CONNECTION");
var mailpit = new MailpitClient(mailpitApi);
var mailpitAvailable = Net.CanConnect(smtpHost, smtpPort) && await mailpit.IsAvailableAsync();
if (requireMailpit && !mailpitAvailable) Check("Mailpit required but unavailable", false, $"{smtpHost}:{smtpPort} / {mailpitApi}");

if (string.IsNullOrWhiteSpace(connectionString)) {
    if (requireDb) Check("Database required (EMAIL_TEST_CONNECTION)", false, "not set");
    else Skip("SQL outbox checks", "EMAIL_TEST_CONNECTION not set");
} else {
    var db = new SqlConnectionStringBuilder(connectionString).InitialCatalog;
    if (!db.StartsWith("YerbulDB_IntegrationTest_", StringComparison.Ordinal)) {
        Check("SAFETY: refuse non-integration database", false, db);
        return 3;
    }
    Console.WriteLine($"== SQL outbox checks against {db} ==");
    var factory = new DbConnectionFactory(connectionString);
    var repo = new EmailOutboxRepository(factory);
    async Task ResetAsync() { using var c = factory.CreateConnection(); await c.ExecuteAsync("DELETE FROM dbo.EmailOutbox"); }
    async Task<T> Scalar<T>(string sql, object? p = null) { using var c = factory.CreateConnection(); return (await c.ExecuteScalarAsync<T>(sql, p))!; }
    async Task Exec(string sql, object? p = null) { using var c = factory.CreateConnection(); await c.ExecuteAsync(sql, p); }
    EmailOutboxService Outbox(EmailOptions o) => new(repo, protector, new StaticOptions(o), loggerFactory.CreateLogger<EmailOutboxService>());
    EmailOutboxProcessor Processor(EmailOptions o, IEmailService? email = null) => new(repo, Renderer(o), email ?? Smtp(o), protector,
        new StaticOptions(o), loggerFactory.CreateLogger<EmailOutboxProcessor>());
    EmailEnqueueRequest Welcome(string to, string? key = null, string lang = "tr") => new() {
        Template = EmailTemplateKind.WelcomeEmail, RecipientAddress = to, Language = lang, IdempotencyKey = key,
        Parameters = new Dictionary<string, string?> { [EmailTemplateCatalog.CustomerName] = "Test Kullanıcı" } };

    await CheckAsync("Migration 023: EmailOutbox table, constraints and indexes exist", async () => {
        var indexes = await Scalar<int>("SELECT COUNT(*) FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.EmailOutbox') AND name IN ('IX_EmailOutbox_Due','IX_EmailOutbox_Completed','UX_EmailOutbox_IdempotencyKey','CIX_EmailOutbox_Sequence')");
        var checks = await Scalar<int>("SELECT COUNT(*) FROM sys.check_constraints WHERE parent_object_id = OBJECT_ID('dbo.EmailOutbox')");
        return (indexes == 4 && checks >= 5, $"indexes={indexes} checks={checks}");
    });
    await ResetAsync();
    var options = MakeOptions();

    await CheckAsync("Outbox persistence: enqueue stores a Pending UTC row with template, language and attempts", async () => {
        var r = await Outbox(options).EnqueueAsync(Welcome($"persist-{runId}@yerbulgo.test", lang: "ar"), default);
        var row = await repo.GetAsync(r.MessageId!.Value, default);
        return (r.Status == EmailEnqueueStatus.Enqueued && row is not null && row.Status == EmailOutboxStatus.Pending &&
                row.TemplateKey == "WelcomeEmail" && row.Language == "ar" && row.AttemptCount == 0 && row.MaxAttempts == 4 &&
                Math.Abs((row.CreatedAtUtc - DateTime.UtcNow).TotalMinutes) < 2 && row.PayloadJson.Contains("Test Kullan"),
            row is null ? "no row" : $"{row.Status} {row.Language} {row.MaxAttempts}");
    });
    await CheckAsync("Duplicate prevention: 8 parallel enqueues with one idempotency key store exactly one row", async () => {
        var key = "dup-" + runId;
        var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Outbox(options).EnqueueAsync(Welcome($"dup-{runId}@yerbulgo.test", key), default)));
        var count = await Scalar<int>("SELECT COUNT(*) FROM dbo.EmailOutbox WHERE IdempotencyKey = @k", new { k = key });
        var ids = results.Select(r => r.MessageId).Distinct().Count();
        return (count == 1 && ids == 1 && results.Count(r => r.Status == EmailEnqueueStatus.Enqueued) == 1 &&
                results.Count(r => r.Status == EmailEnqueueStatus.Duplicate) == 7, $"rows={count} ids={ids}");
    });
    await ResetAsync();
    await CheckAsync("Concurrent workers: parallel claims never hand out the same message", async () => {
        for (var i = 0; i < 60; i++) await Outbox(options).EnqueueAsync(Welcome($"conc-{i}-{runId}@yerbulgo.test"), default);
        async Task<List<Guid>> Worker() {
            var mine = new List<Guid>();
            while (true) {
                var batch = await repo.ClaimBatchAsync(7, Guid.NewGuid(), DateTime.UtcNow, DateTime.UtcNow.AddMinutes(5), default);
                if (batch.Count == 0) return mine;
                mine.AddRange(batch.Select(b => b.Id));
            }
        }
        var all = (await Task.WhenAll(Worker(), Worker(), Worker(), Worker())).SelectMany(x => x).ToList();
        return (all.Count == 60 && all.Distinct().Count() == 60, $"claimed={all.Count} distinct={all.Distinct().Count()}");
    });
    await ResetAsync();
    await CheckAsync("Fencing: a stale worker cannot overwrite a message re-claimed after its lease expired", async () => {
        var r = await Outbox(options).EnqueueAsync(Welcome($"fence-{runId}@yerbulgo.test"), default);
        var oldLock = Guid.NewGuid();
        await repo.ClaimBatchAsync(1, oldLock, DateTime.UtcNow, DateTime.UtcNow.AddSeconds(-1), default); // lease already expired
        var newLock = Guid.NewGuid();
        var reclaimed = await repo.ClaimBatchAsync(1, newLock, DateTime.UtcNow, DateTime.UtcNow.AddMinutes(5), default);
        var staleWrite = await repo.MarkSentAsync(r.MessageId!.Value, oldLock, DateTime.UtcNow, "stale", default);
        var row = await repo.GetAsync(r.MessageId.Value, default);
        return (reclaimed.Count == 1 && reclaimed[0].AttemptCount == 2 && !staleWrite && row!.Status == EmailOutboxStatus.Processing && row.LockId == newLock,
            $"reclaimed={reclaimed.Count} stale={staleWrite} status={row?.Status}");
    });
    await ResetAsync();
    await CheckAsync("Retry scheduling: transient SMTP failure -> Pending, attempt 1, next attempt = now + base delay, sanitized error", async () => {
        var failing = MakeOptions(o => { o.Port = Net.ClosedPort(); o.Username = "synthetic"; o.Password = Sentinel; });
        var r = await Outbox(failing).EnqueueAsync(Welcome($"retry-{runId}@yerbulgo.test"), default);
        var before = DateTime.UtcNow;
        var batch = await Processor(failing).ProcessBatchAsync(default);
        var row = await repo.GetAsync(r.MessageId!.Value, default);
        var delay = (row!.NextAttemptAtUtc - before).TotalSeconds;
        return (batch.Retried == 1 && row.Status == EmailOutboxStatus.Pending && row.AttemptCount == 1 && delay is >= 28 and <= 40 &&
                row.LockId is null && !string.IsNullOrEmpty(row.LastError) && !row.LastError!.Contains(Sentinel),
            $"{row.Status} attempts={row.AttemptCount} delay={delay:F1}s error={row.LastError}");
    });
    await ResetAsync();
    await CheckAsync("Retry exhaustion: after MaxRetryCount the message is Failed permanently", async () => {
        var failing = MakeOptions(o => { o.Port = Net.ClosedPort(); o.MaxRetryCount = 1; });
        var r = await Outbox(failing).EnqueueAsync(Welcome($"exhaust-{runId}@yerbulgo.test"), default);
        await Processor(failing).ProcessBatchAsync(default);
        await Exec("UPDATE dbo.EmailOutbox SET NextAttemptAtUtc = DATEADD(SECOND, -1, SYSUTCDATETIME()) WHERE Id = @Id", new { Id = r.MessageId });
        var second = await Processor(failing).ProcessBatchAsync(default);
        var row = await repo.GetAsync(r.MessageId!.Value, default);
        var third = await Processor(failing).ProcessBatchAsync(default);
        return (second.Failed == 1 && row!.Status == EmailOutboxStatus.Failed && row.AttemptCount == 2 && row.CompletedAtUtc is not null &&
                row.LastError!.Contains("Retry limit") && third.Claimed == 0, $"{row?.Status} {row?.AttemptCount} {row?.LastError}");
    });
    await ResetAsync();
    await CheckAsync("Permanent SMTP rejection is not retried", async () => {
        var permanent = new FixedResultEmailService(EmailSendResult.Permanent("SMTP 550 RecipientNotAccepted."));
        var r = await Outbox(options).EnqueueAsync(Welcome($"perm-{runId}@yerbulgo.test"), default);
        await Processor(options, permanent).ProcessBatchAsync(default);
        var row = await repo.GetAsync(r.MessageId!.Value, default);
        return (row!.Status == EmailOutboxStatus.Failed && row.AttemptCount == 1, $"{row.Status}");
    });
    await ResetAsync();
    await CheckAsync("Disabled delivery at send time is never recorded as Sent", async () => {
        var disabled = new FixedResultEmailService(EmailSendResult.Disabled());
        var r = await Outbox(options).EnqueueAsync(Welcome($"disabled-{runId}@yerbulgo.test"), default);
        await Processor(options, disabled).ProcessBatchAsync(default);
        var row = await repo.GetAsync(r.MessageId!.Value, default);
        return (row!.Status == EmailOutboxStatus.Pending && row.AttemptCount == 0 && row.SentAtUtc is null, $"{row.Status} {row.AttemptCount}");
    });
    await ResetAsync();
    await CheckAsync("Stale authentication message: expired before delivery -> Cancelled, never sent", async () => {
        var recorder = new FixedResultEmailService(EmailSendResult.Accepted("250 OK"));
        var r = await Outbox(options).EnqueueAsync(new EmailEnqueueRequest {
            Template = EmailTemplateKind.PasswordReset, RecipientAddress = $"stale-{runId}@yerbulgo.test", ExpiresAtUtc = DateTime.UtcNow.AddSeconds(2),
            Parameters = new Dictionary<string, string?> { [EmailTemplateCatalog.ExpirationMinutes] = "1" },
            SensitiveParameters = new Dictionary<string, string?> { [EmailTemplateCatalog.ActionUrl] = BaseUrl + "/reset?token=stale" } }, default);
        await Task.Delay(2500);
        var batch = await Processor(options, recorder).ProcessBatchAsync(default);
        var row = await repo.GetAsync(r.MessageId!.Value, default);
        return (batch.ExpiredBeforeClaim == 1 && row!.Status == EmailOutboxStatus.Cancelled && recorder.Calls == 0, $"{row?.Status} calls={recorder.Calls}");
    });
    await ResetAsync();
    await CheckAsync("Template rendering failure -> Failed (not retried), no SMTP call", async () => {
        var recorder = new FixedResultEmailService(EmailSendResult.Accepted("250 OK"));
        var id = Guid.NewGuid();
        await Exec(@"INSERT dbo.EmailOutbox (Id, RecipientAddress, TemplateKey, Language, PayloadJson, Status, MaxAttempts, NextAttemptAtUtc)
                     VALUES (@Id, @To, N'BusinessApproved', N'tr', N'{}', N'Pending', 3, SYSUTCDATETIME())",
            new { Id = id, To = $"render-{runId}@yerbulgo.test" });
        var batch = await Processor(options, recorder).ProcessBatchAsync(default);
        var row = await repo.GetAsync(id, default);
        return (batch.Failed == 1 && row!.Status == EmailOutboxStatus.Failed && row.LastError!.Contains("BusinessName") && recorder.Calls == 0,
            $"{row?.Status} {row?.LastError}");
    });
    await ResetAsync();
    await CheckAsync("Abandoned final-attempt lease is marked Failed (outcome unknown)", async () => {
        var r = await Outbox(MakeOptions(o => o.MaxRetryCount = 0)).EnqueueAsync(Welcome($"abandon-{runId}@yerbulgo.test"), default);
        await repo.ClaimBatchAsync(1, Guid.NewGuid(), DateTime.UtcNow, DateTime.UtcNow.AddSeconds(-1), default);
        var failed = await repo.FailExhaustedLeasesAsync(DateTime.UtcNow, default);
        var row = await repo.GetAsync(r.MessageId!.Value, default);
        return (failed == 1 && row!.Status == EmailOutboxStatus.Failed && row.LastError!.Contains("outcome unknown"), $"{row?.Status}");
    });
    await ResetAsync();
    await CheckAsync("Shutdown during SMTP send: in-flight message keeps its lease, untouched messages are released without using an attempt", async () => {
        using var silent = new SilentSmtpServer();
        var slow = MakeOptions(o => { o.Port = silent.Port; o.ConnectionTimeoutSeconds = 30; o.Outbox.LeaseSeconds = 900; });
        for (var i = 0; i < 3; i++) await Outbox(slow).EnqueueAsync(Welcome($"shutdown-{i}-{runId}@yerbulgo.test"), default);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(1));
        var batch = await Processor(slow).ProcessBatchAsync(cts.Token);
        var processing = await Scalar<int>("SELECT COUNT(*) FROM dbo.EmailOutbox WHERE Status = N'Processing'");
        var releasedRows = await Scalar<int>("SELECT COUNT(*) FROM dbo.EmailOutbox WHERE Status = N'Pending' AND AttemptCount = 0 AND LockId IS NULL");
        return (batch.Claimed == 3 && batch.Released == 2 && processing == 1 && releasedRows == 2, $"released={batch.Released} processing={processing} pendingClean={releasedRows}");
    });
    await ResetAsync();
    await CheckAsync("Retention cleanup deletes only finished messages older than the cutoff", async () => {
        var oldId = Guid.NewGuid(); var pendingId = Guid.NewGuid();
        await Exec(@"INSERT dbo.EmailOutbox (Id, RecipientAddress, TemplateKey, Language, Status, MaxAttempts, NextAttemptAtUtc, SentAtUtc, CompletedAtUtc)
                     VALUES (@Old, N'old@yerbulgo.test', N'WelcomeEmail', N'tr', N'Sent', 3, SYSUTCDATETIME(), DATEADD(DAY,-40,SYSUTCDATETIME()), DATEADD(DAY,-40,SYSUTCDATETIME()));
                     INSERT dbo.EmailOutbox (Id, RecipientAddress, TemplateKey, Language, Status, MaxAttempts, NextAttemptAtUtc, CreatedAtUtc)
                     VALUES (@Pending, N'pending@yerbulgo.test', N'WelcomeEmail', N'tr', N'Pending', 3, DATEADD(DAY,1,SYSUTCDATETIME()), DATEADD(DAY,-40,SYSUTCDATETIME()));",
            new { Old = oldId, Pending = pendingId });
        var deleted = await repo.DeleteCompletedBeforeAsync(DateTime.UtcNow.AddDays(-30), 500, default);
        return (deleted == 1 && await repo.GetAsync(oldId, default) is null && await repo.GetAsync(pendingId, default) is not null, $"deleted={deleted}");
    });
    await ResetAsync();

    if (!mailpitAvailable) {
        Skip("Mailpit delivery checks", $"Mailpit not reachable at {smtpHost}:{smtpPort} / {mailpitApi}");
    } else {
        Console.WriteLine("== Mailpit delivery checks (local SMTP sink) ==");
        await CheckAsync("Worker restart: message abandoned by a crashed worker is recovered and delivered", async () => {
            var to = $"restart-{runId}@yerbulgo.test";
            var r = await Outbox(options).EnqueueAsync(Welcome(to), default);
            await repo.ClaimBatchAsync(1, Guid.NewGuid(), DateTime.UtcNow, DateTime.UtcNow.AddSeconds(-1), default); // crash after claim
            var batch = await Processor(options).ProcessBatchAsync(default);
            var row = await repo.GetAsync(r.MessageId!.Value, default);
            var found = await mailpit.WaitForMessagesToAsync(to, 1, TimeSpan.FromSeconds(10));
            return (batch.Sent == 1 && row!.Status == EmailOutboxStatus.Sent && row.AttemptCount == 2 && found.Count == 1, $"{row?.Status} found={found.Count}");
        });
        await ResetAsync();
        await CheckAsync("Mailpit: outbox worker delivers tr/en/ar messages with exact UTF-8 subjects, HTML, text and inline logo", async () => {
            var to = $"delivery-{runId}@yerbulgo.test";
            var outbox = Outbox(options);
            var tr = await outbox.EnqueueAsync(Welcome(to, lang: "tr"), default);
            var en = await outbox.EnqueueAsync(new EmailEnqueueRequest { Template = EmailTemplateKind.BusinessApproved, RecipientAddress = to, Language = "en",
                Parameters = new Dictionary<string, string?> { [EmailTemplateCatalog.BusinessName] = "Çınaraltı Kahve" } }, default);
            var resetUrl = BaseUrl + "/reset-password?token=MAILPIT-ONLY-" + runId;
            var ar = await outbox.EnqueueAsync(new EmailEnqueueRequest { Template = EmailTemplateKind.PasswordReset, RecipientAddress = to, Language = "ar",
                ExpiresAtUtc = DateTime.UtcNow.AddMinutes(30), Parameters = new Dictionary<string, string?> { [EmailTemplateCatalog.ExpirationMinutes] = "30" },
                SensitiveParameters = new Dictionary<string, string?> { [EmailTemplateCatalog.ActionUrl] = resetUrl } }, default);
            var batch = await Processor(options).ProcessBatchAsync(default);
            var messages = await mailpit.WaitForMessagesToAsync(to, 3, TimeSpan.FromSeconds(15));
            var subjects = messages.Select(m => m.GetProperty("Subject").GetString()).ToHashSet();
            var expected = new[] { "YerBulGo'ya Hoş Geldin!", "Your business is live on YerBulGo!", "إعادة تعيين كلمة المرور" };
            var arMsg = messages.First(m => m.GetProperty("Subject").GetString() == expected[2]);
            var detail = await mailpit.GetMessageAsync(arMsg.GetProperty("ID").GetString()!);
            var html = detail.GetProperty("HTML").GetString() ?? "";
            var text = detail.GetProperty("Text").GetString() ?? "";
            var inline = detail.GetProperty("Inline").GetArrayLength();
            var arRow = await repo.GetAsync(ar.MessageId!.Value, default);
            var rows = await Scalar<int>("SELECT COUNT(*) FROM dbo.EmailOutbox WHERE Status = N'Sent' AND SentAtUtc IS NOT NULL AND ProviderMessageId IS NOT NULL");
            var headers = await mailpit.GetHeadersAsync(arMsg.GetProperty("ID").GetString()!);
            var messageIdHeader = headers.GetProperty("Message-Id")[0].GetString() ?? "";
            Console.WriteLine($"     Mailpit evidence: {messages.Count} message(s) to {to}; subjects: {string.Join(" | ", subjects)}");
            return (batch.Sent == 3 && expected.All(subjects.Contains) && html.Contains("dir=\"rtl\"") && html.Contains(resetUrl) &&
                    text.Contains(resetUrl) && inline == 1 && rows == 3 && !arRow!.PayloadJson.Contains("MAILPIT-ONLY") &&
                    !(arRow.ProtectedPayload ?? "").Contains("MAILPIT-ONLY") && messageIdHeader.Contains(ar.MessageId.Value.ToString("N")),
                $"sent={batch.Sent} subjects={string.Join("|", subjects)} inline={inline} rows={rows} msgid={messageIdHeader}");
        });
        await ResetAsync();
    }
}

if (string.IsNullOrWhiteSpace(connectionString) && mailpitAvailable) {
    Console.WriteLine("== Mailpit direct SMTP check ==");
}
if (mailpitAvailable) {
    await CheckAsync("Mailpit: direct SmtpEmailService delivery is accepted and visible through the local API", async () => {
        var to = $"direct-{runId}@yerbulgo.test";
        var rendered = Renderer(MakeOptions()).Render(EmailTemplateKind.BusinessRegistrationReceived, "tr", SampleParameters(EmailTemplateKind.BusinessRegistrationReceived));
        var id = Guid.NewGuid();
        var result = await Smtp(MakeOptions()).SendAsync(new EmailMessage { MessageId = id, ToAddress = to, ToName = "Ayşe Örnek",
            Subject = rendered.Subject, HtmlBody = rendered.HtmlBody, TextBody = rendered.TextBody, Language = "tr",
            TemplateKey = "BusinessRegistrationReceived", InlineResources = rendered.InlineResources }, default);
        var found = await mailpit.WaitForMessagesToAsync(to, 1, TimeSpan.FromSeconds(10));
        var subject = found.FirstOrDefault().ValueKind == JsonValueKind.Object ? found[0].GetProperty("Subject").GetString() : null;
        return (result.IsAccepted && found.Count == 1 && subject == "İşletme Başvurunu Aldık", $"{result.Status} {result.ProviderResponse} found={found.Count} subject={subject}");
    });
} else if (!requireMailpit) {
    Skip("Mailpit direct delivery", "Mailpit not reachable");
}

Check("No secret value appears anywhere in captured logs", !logs.All.Contains(Sentinel));

Console.WriteLine();
Console.WriteLine($"Email infrastructure checks: {passed} passed, {failures} failed, {skipped} skipped.");
Console.WriteLine(failures == 0 ? "Email infrastructure checks passed." : $"Email infrastructure checks FAILED ({failures} failure(s)).");
return failures == 0 ? 0 : 1;

sealed class FixedResultEmailService(EmailSendResult result) : IEmailService {
    public int Calls;
    public Task<EmailSendResult> SendAsync(EmailMessage message, CancellationToken cancellationToken) {
        Interlocked.Increment(ref Calls);
        return Task.FromResult(result);
    }
}

sealed class TestHostEnvironment(string name) : IHostEnvironment {
    public string EnvironmentName { get; set; } = name;
    public string ApplicationName { get; set; } = "EmailInfrastructureChecks";
    public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
    public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = new Microsoft.Extensions.FileProviders.NullFileProvider();
}

static class OptionsExtensions {
    public static EmailOptions With(this EmailOptions source, Action<EmailOptions> change) {
        var copy = new EmailOptions {
            Enabled = source.Enabled, Provider = source.Provider, Host = source.Host, Port = source.Port, Username = source.Username,
            Password = source.Password, SenderName = source.SenderName, SenderAddress = source.SenderAddress,
            ReplyToAddress = source.ReplyToAddress, SupportAddress = source.SupportAddress, Security = source.Security,
            ConnectionTimeoutSeconds = source.ConnectionTimeoutSeconds, MaxRetryCount = source.MaxRetryCount,
            RetryDelaySeconds = source.RetryDelaySeconds, MaxRetryDelaySeconds = source.MaxRetryDelaySeconds,
            PublicBaseUrl = source.PublicBaseUrl, LogoUrl = source.LogoUrl, DefaultLanguage = source.DefaultLanguage, Outbox = source.Outbox
        };
        change(copy);
        return copy;
    }
}
