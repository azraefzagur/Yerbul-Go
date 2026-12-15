using System.Text.Json;

namespace Yerbul.Web.Services;

public static class BusinessFeatures
{
    public static readonly string[] Keys = ["wifi", "sockets", "outdoor", "accessible", "pets", "vegan"];

    public static bool HasAll(string? amenitiesJson, IEnumerable<string> required)
    {
        var values = Parse(amenitiesJson);
        return required.All(key => values.TryGetValue(key, out var value) && value == true);
    }

    public static Dictionary<string, bool?> Parse(string? amenitiesJson)
    {
        var values = Keys.ToDictionary(key => key, _ => (bool?)null);
        if (string.IsNullOrWhiteSpace(amenitiesJson)) return values;
        try
        {
            using var json = JsonDocument.Parse(amenitiesJson);
            if (json.RootElement.ValueKind != JsonValueKind.Object) return values;
            foreach (var key in Keys)
                if (json.RootElement.TryGetProperty(key, out var value))
                    values[key] = value.ValueKind switch
                    {
                        JsonValueKind.True => true,
                        JsonValueKind.False => false,
                        _ => null
                    };
        }
        catch (JsonException) { }
        return values;
    }

    public static string Merge(string? existingJson, IReadOnlyDictionary<string, bool?> changes)
    {
        Dictionary<string, JsonElement> values;
        try { values = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(existingJson ?? "{}") ?? []; }
        catch (JsonException) { values = []; }
        foreach (var (key, value) in changes)
            values[key] = JsonSerializer.SerializeToElement(value);
        return JsonSerializer.Serialize(values);
    }

    public static string[] RequestedByMessage(string message)
    {
        var text = message.ToLowerInvariant();
        var required = new List<string>();
        if (text.Contains("wi-fi") || text.Contains("wifi") || text.Contains("واي فاي")) required.Add("wifi");
        if (text.Contains("priz") || text.Contains("socket") || text.Contains("outlet") || text.Contains("مقبس")) required.Add("sockets");
        if (text.Contains("açık alan") || text.Contains("outdoor") || text.Contains("جلسات خارجية")) required.Add("outdoor");
        if (text.Contains("erişilebilir") || text.Contains("wheelchair") || text.Contains("كرسي متحرك")) required.Add("accessible");
        if (text.Contains("evcil hayvan") || text.Contains("pet friendly") || text.Contains("حيوانات أليفة")) required.Add("pets");
        if (text.Contains("vegan") || text.Contains("نباتي")) required.Add("vegan");
        return [.. required];
    }
}
