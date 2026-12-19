using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using Yerbul.Domain;
using Yerbul.Domain.Email;

namespace Yerbul.Application.Email;

/// <summary>
/// Renders the 12 transactional templates from one shared HTML layout, one
/// shared plain-text layout and per-language JSON resources. All resources
/// are embedded in Yerbul.Application.dll, so a published application always
/// carries them.
///
/// Every caller-supplied value is HTML-encoded (and wrapped in &lt;bdi&gt; for
/// correct mixed-direction display). Resource strings are trusted content.
/// </summary>
public sealed partial class EmailTemplateRenderer : IEmailTemplateRenderer {
    public const string LogoContentId = "yerbulgo-logo";
    public const string LogoFileName = "yerbulgo-logo.png";
    private const string ResourcePrefix = "Yerbul.Application.Email.Templates.";

    private const string LatinFont = "Inter, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif";
    private const string ArabicFont = "Tahoma, 'Segoe UI', 'Noto Sans Arabic', Arial, sans-serif";
    private const string Navy = "#06132b";
    private const string Body = "#334155";
    private const string Muted = "#526177";
    private const string Accent = "#06758f"; // 5.3:1 on white (WCAG AA for normal text)
    private const string Soft = "#eef6fb";

    private static readonly Lazy<TemplateResources> Resources = new(TemplateResources.Load);

    private readonly IOptionsMonitor<EmailOptions> _options;
    private readonly TimeProvider _time;

    public EmailTemplateRenderer(IOptionsMonitor<EmailOptions> options, TimeProvider? time = null) {
        _options = options;
        _time = time ?? TimeProvider.System;
    }

    /// <summary>Names of the embedded resources (used by publish verification).</summary>
    public static IReadOnlyList<string> EmbeddedResourceNames =>
        typeof(EmailTemplateRenderer).Assembly.GetManifestResourceNames()
            .Where(n => n.StartsWith(ResourcePrefix, StringComparison.Ordinal)).OrderBy(n => n).ToList();

    /// <summary>Loads and checks every resource; throws if anything is missing.</summary>
    public static void EnsureResourcesLoaded() => _ = Resources.Value;

    public RenderedEmail Render(EmailTemplateKind template, string? language, IReadOnlyDictionary<string, string?> parameters) {
        var options = _options.CurrentValue;
        var definition = EmailTemplateCatalog.Get(template);
        var lang = EmailTemplateCatalog.NormalizeLanguage(language, options.DefaultLanguage);
        var resources = Resources.Value;
        var strings = resources.Languages[lang];
        if (!strings.Templates.TryGetValue(template.ToString(), out var text))
            throw new EmailTemplateException($"Template '{template}' has no '{lang}' resources.");

        var culture = CultureFor(lang);
        var values = PrepareValues(definition, parameters, options, culture);
        var rtl = lang == "ar";
        var align = rtl ? "right" : "left";
        var font = rtl ? ArabicFont : LatinFont;

        string Html(string s) => Expand(s, strings.Common, values, html: true);
        string Plain(string s) => Expand(s, strings.Common, values, html: false);

        var subject = Plain(text.Subject);
        if (subject.Contains('\r') || subject.Contains('\n')) throw new EmailTemplateException("Subject must be a single line.");

        var greeting = values.ContainsKey(EmailTemplateCatalog.CustomerName) ? strings.Common["greeting"] : strings.Common["greetingAnonymous"];
        string? linkUrl = definition.Link switch {
            EmailLinkKind.AppPath => values["AppUrl"] + (definition.AppPath ?? "/"),
            EmailLinkKind.ActionUrl => values[EmailTemplateCatalog.ActionUrl],
            _ => null
        };
        if (linkUrl is not null && string.IsNullOrWhiteSpace(text.Button))
            throw new EmailTemplateException($"Template '{template}' ({lang}) needs a button label.");

        // ---------------- HTML ----------------
        var h = new StringBuilder();
        h.Append($"<p style=\"margin:0 0 16px 0;font-size:16px;line-height:24px;color:{Body};\">{Html(greeting)}</p>");
        h.Append($"<h1 class=\"yb-heading\" style=\"margin:0 0 16px 0;font-family:{font};font-size:26px;line-height:34px;font-weight:800;color:{Navy};\">{Html(text.Heading)}</h1>");
        foreach (var paragraph in text.Paragraphs)
            h.Append($"<p style=\"margin:0 0 16px 0;font-size:16px;line-height:26px;color:{Body};\">{Html(paragraph)}</p>");
        if (text.Details.Count > 0) {
            h.Append($"<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"margin:8px 0 24px 0;background-color:{Soft};border-radius:12px;\">");
            foreach (var detail in text.Details) {
                h.Append($"<tr><td dir=\"{(rtl ? "rtl" : "ltr")}\" style=\"padding:12px 18px 0 18px;font-family:{font};font-size:13px;line-height:18px;color:{Muted};text-align:{align};\">{Html(detail.Label)}</td></tr>");
                h.Append($"<tr><td dir=\"{(rtl ? "rtl" : "ltr")}\" style=\"padding:2px 18px 12px 18px;font-family:{font};font-size:16px;line-height:24px;font-weight:700;color:{Navy};text-align:{align};word-break:break-word;\">{Html(detail.Value)}</td></tr>");
            }
            h.Append("</table>");
        }
        if (linkUrl is not null) {
            var href = Encode(linkUrl);
            h.Append($"<table role=\"presentation\" class=\"yb-button\" align=\"{align}\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"margin:8px 0 24px 0;\"><tr>");
            h.Append($"<td align=\"center\" bgcolor=\"{Accent}\" style=\"border-radius:10px;background-color:{Accent};\">");
            h.Append($"<a href=\"{href}\" target=\"_blank\" rel=\"noopener\" style=\"display:inline-block;padding:14px 28px;font-family:{font};font-size:16px;font-weight:700;line-height:20px;color:#ffffff;text-decoration:none;border-radius:10px;\">{Html(text.Button!)}</a>");
            h.Append("</td></tr></table>");
            h.Append("<div style=\"clear:both;line-height:0;font-size:0;\">&nbsp;</div>");
            h.Append($"<p style=\"margin:0 0 16px 0;font-size:13px;line-height:20px;color:{Muted};\">{Html(strings.Common["buttonFallback"])}<br>");
            h.Append($"<a href=\"{href}\" target=\"_blank\" rel=\"noopener\" style=\"color:{Accent};text-decoration:underline;word-break:break-all;\"><span dir=\"ltr\">{href}</span></a></p>");
        }
        foreach (var notice in text.Notices)
            h.Append($"<p style=\"margin:0 0 12px 0;font-size:14px;line-height:22px;color:{Muted};\">{Html(notice)}</p>");
        h.Append($"<p style=\"margin:24px 0 0 0;font-size:16px;line-height:24px;font-weight:700;color:{Navy};\">{Html(strings.Common["signoff"])}</p>");

        var footer = new StringBuilder();
        footer.Append($"<p style=\"margin:0 0 6px 0;\">{Html(strings.Common["footerReason"])}</p>");
        if (values.ContainsKey("SupportAddress")) {
            var support = Encode(values["SupportAddress"]);
            footer.Append($"<p style=\"margin:0 0 6px 0;\">{Html(strings.Common["footerSupport"]).Replace($"<bdi>{support}</bdi>", $"<a href=\"mailto:{support}\" style=\"color:{Accent};\"><span dir=\"ltr\">{support}</span></a>")}</p>");
        }
        footer.Append($"<p style=\"margin:0 0 6px 0;\">{Html(strings.Common["footerAutomated"])}</p>");
        footer.Append($"<p style=\"margin:0;\">{Html(strings.Common["footerCopyright"])}</p>");

        var inline = new List<EmailInlineResource>();
        string logo;
        var logoAlt = Encode(strings.Common["logoAlt"]);
        var logoStyle = $"display:inline-block;width:200px;max-width:200px;height:auto;border:0;font-family:{LatinFont};font-size:26px;line-height:42px;font-weight:800;color:{Navy};";
        if (!string.IsNullOrWhiteSpace(options.LogoUrl)) {
            logo = $"<img src=\"{Encode(options.LogoUrl)}\" width=\"200\" alt=\"{logoAlt}\" style=\"{logoStyle}\">";
        } else {
            logo = $"<img src=\"cid:{LogoContentId}\" width=\"200\" height=\"42\" alt=\"{logoAlt}\" style=\"{logoStyle}\">";
            inline.Add(new EmailInlineResource(LogoContentId, LogoFileName, "image/png", resources.Logo));
        }

        var html = resources.HtmlLayout
            .Replace("[[lang]]", lang)
            .Replace("[[dir]]", rtl ? "rtl" : "ltr")
            .Replace("[[align]]", align)
            .Replace("[[fontFamily]]", font)
            .Replace("[[subject]]", Encode(subject))
            .Replace("[[preheader]]", Html(text.Preheader))
            .Replace("[[logo]]", logo)
            .Replace("[[footer]]", footer.ToString())
            .Replace("[[content]]", h.ToString());

        // ---------------- Plain text ----------------
        var t = new StringBuilder();
        t.AppendLine(Plain(greeting)).AppendLine();
        t.AppendLine(Plain(text.Heading)).AppendLine();
        foreach (var paragraph in text.Paragraphs) t.AppendLine(Plain(paragraph)).AppendLine();
        foreach (var detail in text.Details) t.AppendLine($"{Plain(detail.Label)}: {Plain(detail.Value)}");
        if (text.Details.Count > 0) t.AppendLine();
        if (linkUrl is not null) t.AppendLine($"{Plain(text.Button!)}:").AppendLine(linkUrl).AppendLine();
        foreach (var notice in text.Notices) t.AppendLine(Plain(notice)).AppendLine();
        t.Append(Plain(strings.Common["signoff"]));

        var f = new StringBuilder();
        f.AppendLine(Plain(strings.Common["footerReason"]));
        if (values.ContainsKey("SupportAddress")) f.AppendLine(Plain(strings.Common["footerSupport"]));
        f.AppendLine(Plain(strings.Common["footerAutomated"]));
        f.Append(Plain(strings.Common["footerCopyright"]));

        var plain = resources.TextLayout.Replace("[[content]]", t.ToString()).Replace("[[footer]]", f.ToString())
            .Replace("\r\n", "\n");

        if (html.Contains("{{") || html.Contains("[[") || plain.Contains("{{") || plain.Contains("[["))
            throw new EmailTemplateException($"Template '{template}' ({lang}) left unresolved placeholders.");

        return new RenderedEmail {
            Subject = subject, HtmlBody = html, TextBody = plain, Language = lang, InlineResources = inline
        };
    }

    private Dictionary<string, string> PrepareValues(EmailTemplateDefinition definition,
        IReadOnlyDictionary<string, string?> parameters, EmailOptions options, CultureInfo culture) {
        var allowed = definition.AllParameters.ToHashSet(StringComparer.Ordinal);
        var unknown = parameters.Keys.Where(k => !allowed.Contains(k)).ToList();
        if (unknown.Count > 0)
            throw new EmailTemplateException($"Template '{definition.Kind}' does not accept variable(s): {string.Join(", ", unknown)}.");

        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (key, raw) in parameters) {
            var value = raw?.Trim();
            if (!string.IsNullOrEmpty(value)) values[key] = value;
        }
        var missing = definition.Required.Where(r => !values.ContainsKey(r)).ToList();
        if (missing.Count > 0)
            throw new EmailTemplateException($"Template '{definition.Kind}' is missing required variable(s): {string.Join(", ", missing)}.");

        foreach (var (key, value) in values.ToList()) {
            var multiline = key is EmailTemplateCatalog.RejectionReason or EmailTemplateCatalog.SuspensionReason;
            var max = key switch {
                EmailTemplateCatalog.ActionUrl => 2048,
                EmailTemplateCatalog.RejectionReason or EmailTemplateCatalog.SuspensionReason => 1000,
                EmailTemplateCatalog.NewEmail => 320,
                _ => 200
            };
            if (value.Length > max) throw new EmailTemplateException($"Variable '{key}' exceeds {max} characters.");
            if (value.Any(c => char.IsControl(c) && !(multiline && (c == '\n' || c == '\r'))))
                throw new EmailTemplateException($"Variable '{key}' contains control characters.");
        }

        if (values.TryGetValue(EmailTemplateCatalog.ExpirationMinutes, out var minutes) &&
            (!int.TryParse(minutes, NumberStyles.None, CultureInfo.InvariantCulture, out var m) || m is < 1 or > 10080))
            throw new EmailTemplateException("Variable 'ExpirationMinutes' must be an integer between 1 and 10080.");
        if (values.TryGetValue(EmailTemplateCatalog.NewEmail, out var newEmail) && !EmailAddressRules.IsValid(newEmail))
            throw new EmailTemplateException("Variable 'NewEmail' must be a valid email address.");

        if (!Uri.TryCreate(options.PublicBaseUrl, UriKind.Absolute, out var baseUri))
            throw new EmailTemplateException("Email:PublicBaseUrl is not configured; links cannot be rendered.");
        var appUrl = baseUri.GetLeftPart(UriPartial.Path).TrimEnd('/');
        values["AppUrl"] = appUrl;

        if (values.TryGetValue(EmailTemplateCatalog.ActionUrl, out var actionUrl)) {
            // Only links back to the configured application are allowed; this blocks link injection.
            if (!Uri.TryCreate(actionUrl, UriKind.Absolute, out var action) ||
                !string.Equals(action.Scheme, baseUri.Scheme, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(action.Authority, baseUri.Authority, StringComparison.OrdinalIgnoreCase) ||
                !action.AbsolutePath.StartsWith(baseUri.AbsolutePath, StringComparison.Ordinal))
                throw new EmailTemplateException("Variable 'ActionUrl' must point to Email:PublicBaseUrl.");
            values[EmailTemplateCatalog.ActionUrl] = action.AbsoluteUri;
        }

        foreach (var key in definition.DateParameters ?? Array.Empty<string>())
            if (values.TryGetValue(key, out var v)) values[key] = FormatDate(key, v, culture, withTime: false);
        foreach (var key in definition.DateTimeParameters ?? Array.Empty<string>())
            if (values.TryGetValue(key, out var v)) values[key] = FormatDate(key, v, culture, withTime: true);

        values["Year"] = TimeZoneInfo.ConvertTime(_time.GetUtcNow(), TurkeyClock.TimeZone).Year.ToString(CultureInfo.InvariantCulture);
        if (!string.IsNullOrWhiteSpace(options.SupportAddress) && EmailAddressRules.IsValid(options.SupportAddress))
            values["SupportAddress"] = options.SupportAddress;
        return values;
    }

    private static string FormatDate(string key, string value, CultureInfo culture, bool withTime) {
        if (!DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var instant))
            throw new EmailTemplateException($"Variable '{key}' must be an ISO-8601 date.");
        var local = TimeZoneInfo.ConvertTime(instant, TurkeyClock.TimeZone);
        return withTime
            ? local.ToString("d MMMM yyyy, HH:mm", culture) + " (UTC+3)"
            : local.ToString("d MMMM yyyy", culture);
    }

    private static CultureInfo CultureFor(string lang) {
        var culture = (CultureInfo)CultureInfo.GetCultureInfo(lang switch { "en" => "en-GB", "ar" => "ar-EG", _ => "tr-TR" }).Clone();
        if (culture.DateTimeFormat.Calendar is not GregorianCalendar) {
            var gregorian = culture.OptionalCalendars.OfType<GregorianCalendar>().FirstOrDefault() ?? new GregorianCalendar();
            culture.DateTimeFormat.Calendar = gregorian;
        }
        return culture;
    }

    private static string Expand(string template, IReadOnlyDictionary<string, string> common,
        IReadOnlyDictionary<string, string> values, bool html) {
        // Resource-level references such as {{expiryNotice}} point at common strings.
        var withCommon = PlaceholderRegex().Replace(template, m =>
            common.TryGetValue(m.Groups[1].Value, out var shared) ? shared : m.Value);
        return PlaceholderRegex().Replace(withCommon, m => {
            var key = m.Groups[1].Value;
            if (!values.TryGetValue(key, out var value))
                throw new EmailTemplateException($"Missing template variable '{key}'.");
            if (!html) return value;
            var encoded = string.Join("<br>", value.Replace("\r\n", "\n").Split('\n').Select(Encode));
            return $"<bdi>{encoded}</bdi>";
        });
    }

    // Encodes < > & " ' (and unsafe characters) but keeps Turkish and Arabic
    // letters as readable UTF-8 instead of numeric entities.
    private static readonly HtmlEncoder Encoder = HtmlEncoder.Create(UnicodeRanges.All);
    private static string Encode(string? value) => Encoder.Encode(value ?? string.Empty);

    [GeneratedRegex(@"\{\{([A-Za-z][A-Za-z0-9]*)\}\}")]
    private static partial Regex PlaceholderRegex();

    // ------------------------------------------------------------------
    private sealed class TemplateResources {
        public required string HtmlLayout { get; init; }
        public required string TextLayout { get; init; }
        public required byte[] Logo { get; init; }
        public required Dictionary<string, LanguageStrings> Languages { get; init; }

        public static TemplateResources Load() {
            var assembly = typeof(EmailTemplateRenderer).Assembly;
            var languages = new Dictionary<string, LanguageStrings>();
            foreach (var lang in EmailTemplateCatalog.SupportedLanguages) {
                var json = ReadText(assembly, $"Localization.{lang}.json");
                var parsed = JsonSerializer.Deserialize<LanguageStrings>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                    ?? throw new EmailTemplateException($"Email resources for '{lang}' are empty.");
                foreach (var key in new[] { "greeting", "greetingAnonymous", "signoff", "buttonFallback", "expiryNotice",
                             "footerReason", "footerSupport", "footerAutomated", "footerCopyright", "logoAlt" })
                    if (!parsed.Common.ContainsKey(key)) throw new EmailTemplateException($"Email resources '{lang}' miss common '{key}'.");
                foreach (var definition in EmailTemplateCatalog.All) {
                    if (!parsed.Templates.TryGetValue(definition.Kind.ToString(), out var t) ||
                        string.IsNullOrWhiteSpace(t.Subject) || string.IsNullOrWhiteSpace(t.Heading) || t.Paragraphs.Count == 0)
                        throw new EmailTemplateException($"Email resources '{lang}' miss template '{definition.Kind}'.");
                }
                languages[lang] = parsed;
            }
            return new TemplateResources {
                HtmlLayout = ReadText(assembly, "layout.html"),
                TextLayout = ReadText(assembly, "layout.txt"),
                Logo = ReadBytes(assembly, "Assets.yerbulgo-logo-email.png"),
                Languages = languages
            };
        }

        private static Stream Open(Assembly assembly, string name) =>
            assembly.GetManifestResourceStream(ResourcePrefix + name)
                ?? throw new EmailTemplateException($"Embedded email resource '{name}' is missing.");

        private static string ReadText(Assembly assembly, string name) {
            using var reader = new StreamReader(Open(assembly, name), Encoding.UTF8);
            return reader.ReadToEnd();
        }

        private static byte[] ReadBytes(Assembly assembly, string name) {
            using var stream = Open(assembly, name);
            using var memory = new MemoryStream();
            stream.CopyTo(memory);
            return memory.ToArray();
        }
    }

    private sealed class LanguageStrings {
        public Dictionary<string, string> Common { get; set; } = new();
        public Dictionary<string, TemplateStrings> Templates { get; set; } = new();
    }

    private sealed class TemplateStrings {
        public string Subject { get; set; } = string.Empty;
        public string Preheader { get; set; } = string.Empty;
        public string Heading { get; set; } = string.Empty;
        public List<string> Paragraphs { get; set; } = new();
        public List<DetailRow> Details { get; set; } = new();
        public string? Button { get; set; }
        public List<string> Notices { get; set; } = new();
    }

    private sealed class DetailRow {
        public string Label { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
    }
}
