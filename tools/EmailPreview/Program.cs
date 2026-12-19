using System.Globalization;
using System.Net;
using System.Text;
using Microsoft.Extensions.Options;
using Yerbul.Application.Email;
using Yerbul.Domain.Email;

// Renders all 12 templates x 3 languages with SYNTHETIC data only.
// Usage: dotnet run --project tools/EmailPreview -- [outputDirectory]
var repoRoot = FindRepoRoot();
var output = Path.GetFullPath(args.Length > 0 ? args[0] : Path.Combine(repoRoot, "artifacts", "email-previews"));
var wwwroot = Path.Combine(repoRoot, "Yerbul.Web", "wwwroot");
if (output.StartsWith(wwwroot, StringComparison.OrdinalIgnoreCase)) {
    Console.Error.WriteLine("Refusing to write previews inside the public wwwroot directory.");
    return 2;
}
Directory.CreateDirectory(output);

var options = new EmailOptions {
    Enabled = false, // previews never deliver anything
    PublicBaseUrl = "https://yerbulgo.example",
    SupportAddress = "destek@yerbulgo.example",
    DefaultLanguage = "tr"
};
var renderer = new EmailTemplateRenderer(new StaticOptions(options));
var nowUtc = new DateTime(2026, 12, 17, 9, 30, 0, DateTimeKind.Utc);

string Iso(DateTime value) => value.ToString("O", CultureInfo.InvariantCulture);
Dictionary<string, string?> Sample(EmailTemplateKind kind, string lang) {
    var name = lang switch { "ar" => "ليلى حداد", "en" => "Elif Example", _ => "Ayşe Örnek" };
    var business = lang switch { "ar" => "مقهى الياسمين", "en" => "Harbour Coffee Lab", _ => "Çınaraltı Kahve Evi" };
    var p = new Dictionary<string, string?> { [EmailTemplateCatalog.CustomerName] = name };
    var link = "https://yerbulgo.example/preview-action?sample=1";
    switch (kind) {
        case EmailTemplateKind.EmailVerification:
        case EmailTemplateKind.PasswordReset:
            p[EmailTemplateCatalog.ActionUrl] = link; p[EmailTemplateCatalog.ExpirationMinutes] = "60"; break;
        case EmailTemplateKind.EmailChangeVerification:
            p[EmailTemplateCatalog.ActionUrl] = link; p[EmailTemplateCatalog.ExpirationMinutes] = "60";
            p[EmailTemplateCatalog.NewEmail] = "yeni.adres@yerbulgo.example"; break;
        case EmailTemplateKind.PasswordChanged:
            p[EmailTemplateCatalog.ChangedAt] = Iso(nowUtc); break;
        case EmailTemplateKind.EmailChanged:
            p[EmailTemplateCatalog.NewEmail] = "yeni.adres@yerbulgo.example"; p[EmailTemplateCatalog.ChangedAt] = Iso(nowUtc); break;
        case EmailTemplateKind.BusinessRegistrationReceived:
            p[EmailTemplateCatalog.BusinessName] = business; p[EmailTemplateCatalog.ApplicationDate] = Iso(nowUtc); break;
        case EmailTemplateKind.BusinessApproved:
            p[EmailTemplateCatalog.BusinessName] = business; break;
        case EmailTemplateKind.BusinessRejected:
            p[EmailTemplateCatalog.BusinessName] = business;
            p[EmailTemplateCatalog.RejectionReason] = lang switch {
                "ar" => "عنوان النشاط التجاري غير مكتمل. يرجى إضافة رقم المبنى.",
                "en" => "The business address is incomplete. Please add the building number.",
                _ => "İşletme adresi eksik. Lütfen bina numarasını ekleyin." }; break;
        case EmailTemplateKind.BusinessSuspended:
            p[EmailTemplateCatalog.BusinessName] = business;
            p[EmailTemplateCatalog.SuspensionReason] = lang switch {
                "ar" => "تم تلقي عدة بلاغات بخصوص معلومات غير صحيحة.",
                "en" => "Several reports about incorrect information were received.",
                _ => "Hatalı bilgiler hakkında birden fazla bildirim alındı." }; break;
        case EmailTemplateKind.PremiumActivated:
            p[EmailTemplateCatalog.SubscriptionEndDate] = Iso(nowUtc.AddDays(30)); break;
        case EmailTemplateKind.PremiumExpiring:
            p[EmailTemplateCatalog.SubscriptionEndDate] = Iso(nowUtc.AddDays(3)); break;
        case EmailTemplateKind.PremiumExpired:
            p[EmailTemplateCatalog.SubscriptionEndDate] = Iso(nowUtc.AddDays(-1)); break;
    }
    return p;
}

var index = new StringBuilder();
index.Append("<!DOCTYPE html><html lang=\"tr\"><head><meta charset=\"utf-8\"><title>YerBulGo e-posta önizlemeleri</title>")
     .Append("<style>body{font-family:Segoe UI,Arial,sans-serif;background:#f5f8fb;color:#06132b;margin:24px}table{border-collapse:collapse;background:#fff}")
     .Append("td,th{border:1px solid #d8e2ec;padding:6px 10px;text-align:left}iframe{border:1px solid #d8e2ec;background:#fff}</style></head><body>")
     .Append("<h1>YerBulGo e-posta önizlemeleri (sentetik veri)</h1><p>Yalnızca yerel geliştirme içindir. Hiçbir e-posta gönderilmez.</p>")
     .Append("<table><tr><th>Şablon</th><th>Dil</th><th>Konu</th><th>Masaüstü</th><th>Mobil</th><th>Metin</th></tr>");

var count = 0;
string? logoFile = null;
foreach (var definition in EmailTemplateCatalog.All.OrderBy(d => (int)d.Kind)) {
    foreach (var lang in EmailTemplateCatalog.SupportedLanguages) {
        var rendered = renderer.Render(definition.Kind, lang, Sample(definition.Kind, lang));
        var dir = Path.Combine(output, lang);
        Directory.CreateDirectory(dir);
        var html = rendered.HtmlBody;
        foreach (var resource in rendered.InlineResources) {
            logoFile ??= Path.Combine(output, resource.FileName);
            File.WriteAllBytes(Path.Combine(output, resource.FileName), resource.Content);
            html = html.Replace("cid:" + resource.ContentId, "../" + resource.FileName);
        }
        var file = definition.Kind.ToString();
        File.WriteAllText(Path.Combine(dir, file + ".html"), html, new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(dir, file + ".txt"), rendered.TextBody, new UTF8Encoding(false));
        var rel = $"{lang}/{file}";
        index.Append($"<tr><td>{file}</td><td>{lang}</td><td dir=\"auto\">{WebUtility.HtmlEncode(rendered.Subject)}</td>")
             .Append($"<td><a href=\"{rel}.html\">aç</a></td><td><iframe src=\"{rel}.html\" width=\"375\" height=\"200\" loading=\"lazy\"></iframe></td>")
             .Append($"<td><a href=\"{rel}.txt\">txt</a></td></tr>");
        count++;
    }
}
index.Append("</table></body></html>");
File.WriteAllText(Path.Combine(output, "index.html"), index.ToString(), new UTF8Encoding(false));
Console.WriteLine($"Rendered {count} previews into {output}");
Console.WriteLine($"Open: {Path.Combine(output, "index.html")}");
return count == EmailTemplateCatalog.All.Count * EmailTemplateCatalog.SupportedLanguages.Count ? 0 : 1;

static string FindRepoRoot() {
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "YerBulGo.sln"))) dir = dir.Parent;
    return dir?.FullName ?? Directory.GetCurrentDirectory();
}

sealed class StaticOptions(EmailOptions value) : IOptionsMonitor<EmailOptions> {
    public EmailOptions CurrentValue => value;
    public EmailOptions Get(string? name) => value;
    public IDisposable? OnChange(Action<EmailOptions, string?> listener) => null;
}
