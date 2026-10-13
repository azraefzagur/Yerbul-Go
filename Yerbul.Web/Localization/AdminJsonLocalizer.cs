using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace Yerbul.Web.Localization;

// Reads the same dictionaries as wwwroot/js/i18n.js. Only fixed admin keys are accepted.
public sealed class AdminJsonLocalizer
{
    private static readonly HashSet<string> Languages = new(StringComparer.Ordinal) { "tr", "en", "ar" };
    private readonly Dictionary<string, JsonElement> _catalogs = new(StringComparer.Ordinal);

    public AdminJsonLocalizer(IWebHostEnvironment environment)
    {
        foreach (var language in Languages)
        {
            var path = Path.Combine(environment.WebRootPath, "i18n", language + ".json");
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            _catalogs[language] = document.RootElement.Clone();
        }
    }

    public string Language(HttpContext context)
    {
        var requested = context.Request.Cookies["yerbul_language"];
        return requested is not null && Languages.Contains(requested) ? requested : "tr";
    }

    public string Text(HttpContext context, string key)
    {
        if (!key.StartsWith("admin.", StringComparison.Ordinal)) return key;
        return Find(_catalogs[Language(context)], key)
            ?? Find(_catalogs["tr"], key)
            ?? key;
    }

    public string Number(HttpContext context, int value) =>
        value.ToString("N0", Culture(Language(context)));

    public string DateTimeUtc(HttpContext context, DateTime value) =>
        System.DateTime.SpecifyKind(value, DateTimeKind.Utc)
            .ToString("dd MMM yyyy HH:mm", Culture(Language(context)));

    public string IsoUtc(DateTime value) =>
        System.DateTime.SpecifyKind(value, DateTimeKind.Utc).ToString("O", CultureInfo.InvariantCulture);

    private static CultureInfo Culture(string language)
    {
        var culture = (CultureInfo)CultureInfo.GetCultureInfo(language switch
        {
            "en" => "en-US",
            "ar" => "ar-EG",
            _ => "tr-TR"
        }).Clone();
        culture.DateTimeFormat.Calendar = new GregorianCalendar();
        return culture;
    }

    private static string? Find(JsonElement catalog, string key)
    {
        foreach (var segment in key.Split('.'))
        {
            if (catalog.ValueKind != JsonValueKind.Object || !catalog.TryGetProperty(segment, out var next))
                return null;
            catalog = next;
        }
        return catalog.ValueKind == JsonValueKind.String ? catalog.GetString() : null;
    }
}
