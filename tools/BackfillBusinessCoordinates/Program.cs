using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Yerbul.Web.Services;

var connectionString = Environment.GetEnvironmentVariable("YERBUL_BACKFILL_CONNECTION");
if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.Error.WriteLine("YERBUL_BACKFILL_CONNECTION is required. No changes made.");
    return 1;
}
var apply = args.Contains("--apply", StringComparer.OrdinalIgnoreCase);
await using var connection = new SqlConnection(connectionString);
await connection.OpenAsync();
var selectedIdsText = args.FirstOrDefault(arg => arg.StartsWith("--selected-ids=", StringComparison.OrdinalIgnoreCase))?
    .Split('=', 2)[1];
if (selectedIdsText is not null)
{
    var selectedIds = selectedIdsText.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
        .Select(value => int.TryParse(value, out var id) ? id : -1).Distinct().Order().ToArray();
    if (selectedIds.Length is < 1 or > 3 || selectedIds.Any(id => id <= 0) ||
        !args.Contains("--resolve-preview", StringComparer.OrdinalIgnoreCase) || apply)
    {
        Console.Error.WriteLine("Use --selected-ids=<one to three IDs> --resolve-preview for a one-time, interactive preview. No changes made.");
        return 1;
    }

    var selected = (await connection.QueryAsync<SelectedBusiness>(@"
SELECT b.Id, b.Address, b.UpdatedAt, b.Latitude, b.Longitude,
       b.CityId, b.DistrictId, b.NeighborhoodId,
       c.Name AS City, d.Name AS District, n.Name AS Neighborhood
FROM Businesses b
LEFT JOIN Cities c ON c.Id = b.CityId
LEFT JOIN Districts d ON d.Id = b.DistrictId
LEFT JOIN Neighborhoods n ON n.Id = b.NeighborhoodId
WHERE b.Id IN @Ids", new { Ids = selectedIds })).ToDictionary(item => item.Id);
    var selectedEndpoint = Environment.GetEnvironmentVariable("YERBUL_GEOCODER_ENDPOINT") ??
        "https://nominatim.openstreetmap.org/search";
    var selectedConfiguration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["Geocoding:Endpoint"] = selectedEndpoint,
        ["Geocoding:UserAgent"] = Environment.GetEnvironmentVariable("YERBUL_GEOCODER_USER_AGENT")
    }).Build();
    using var selectedHttp = new HttpClient();
    using var selectedCache = new MemoryCache(new MemoryCacheOptions());
    var selectedGeocoder = new BusinessAddressGeocoder(selectedHttp, selectedCache, selectedConfiguration);
    var resolved = new List<(SelectedBusiness Business, BusinessGeocodeResult Location)>();
    var selectedSkipped = new Dictionary<int, string>();
    Console.WriteLine($"Provider: {new Uri(selectedEndpoint).Host}. OSM data © OpenStreetMap contributors (ODbL).");
    foreach (var id in selectedIds)
    {
        if (!selected.TryGetValue(id, out var business))
        {
            selectedSkipped[id] = "record not found";
            Console.WriteLine($"{id}: skipped ({selectedSkipped[id]})");
            continue;
        }
        if (business.Latitude is not null || business.Longitude is not null)
        {
            selectedSkipped[id] = "one or both coordinates already exist";
            Console.WriteLine($"{id}: skipped ({selectedSkipped[id]})");
            continue;
        }
        if (string.IsNullOrWhiteSpace(business.Address))
        {
            selectedSkipped[id] = "address is empty";
            Console.WriteLine($"{id}: skipped ({selectedSkipped[id]})");
            continue;
        }
        Console.WriteLine($"{id}: address: {business.Address} | {business.Neighborhood}, {business.District}, {business.City}");
        var outcome = await selectedGeocoder.GeocodeAsync(new BusinessAddress(
            business.Address, business.City, business.District, business.Neighborhood), CancellationToken.None);
        if (outcome.Location is null)
        {
            selectedSkipped[id] = outcome.Failure.ToString();
            Console.WriteLine($"{id}: skipped ({selectedSkipped[id]})");
            continue;
        }
        resolved.Add((business, outcome.Location));
        Console.WriteLine($"{id}: precise match: {outcome.Location.Latitude}, {outcome.Location.Longitude}");
    }
    Console.WriteLine($"Preview complete. Precise: {resolved.Count}; skipped: {selectedSkipped.Count}. No changes made yet.");
    if (resolved.Count == 0) return 0;
    Console.WriteLine("Type APPLY to save only these previewed precise coordinates; anything else exits without writing:");
    if (Console.ReadLine() != "APPLY")
    {
        Console.WriteLine("No changes made.");
        return 0;
    }
    var selectedUpdated = 0;
    foreach (var (business, location) in resolved)
    {
        var affected = await connection.ExecuteAsync(@"
UPDATE Businesses SET Latitude = @Latitude, Longitude = @Longitude, UpdatedAt = GETUTCDATE()
WHERE Id = @Id AND Address = @Address AND UpdatedAt = @UpdatedAt
  AND ((CityId = @CityId) OR (CityId IS NULL AND @CityId IS NULL))
  AND ((DistrictId = @DistrictId) OR (DistrictId IS NULL AND @DistrictId IS NULL))
  AND ((NeighborhoodId = @NeighborhoodId) OR (NeighborhoodId IS NULL AND @NeighborhoodId IS NULL))
  AND Latitude IS NULL AND Longitude IS NULL", new
        {
            business.Id, business.Address, business.UpdatedAt,
            business.CityId, business.DistrictId, business.NeighborhoodId,
            location.Latitude, location.Longitude
        });
        if (affected == 1) selectedUpdated++;
        else selectedSkipped[business.Id] = "address, region, timestamp, or coordinates changed since preview";
        Console.WriteLine($"{business.Id}: {(affected == 1 ? "updated" : $"skipped ({selectedSkipped[business.Id]})")}");
    }
    Console.WriteLine($"Updated: {selectedUpdated}; skipped: {selectedSkipped.Count}. Skipped IDs: " +
        string.Join(", ", selectedSkipped.OrderBy(pair => pair.Key).Select(pair => $"{pair.Key} ({pair.Value})")));
    return 0;
}
const string pendingSql = @"
SELECT b.Id, b.Address, b.UpdatedAt, c.Name AS City, d.Name AS District, n.Name AS Neighborhood
FROM Businesses b
LEFT JOIN Cities c ON c.Id = b.CityId
LEFT JOIN Districts d ON d.Id = b.DistrictId
LEFT JOIN Neighborhoods n ON n.Id = b.NeighborhoodId
WHERE b.Address IS NOT NULL AND LEN(LTRIM(RTRIM(b.Address))) > 0
  AND b.Latitude IS NULL AND b.Longitude IS NULL
ORDER BY b.Id";
var pending = (await connection.QueryAsync<PendingBusiness>(pendingSql)).ToList();
var partial = await connection.ExecuteScalarAsync<int>(@"
SELECT COUNT(*) FROM Businesses WHERE Address IS NOT NULL AND LEN(LTRIM(RTRIM(Address))) > 0
  AND ((Latitude IS NULL AND Longitude IS NOT NULL) OR (Latitude IS NOT NULL AND Longitude IS NULL))");
Console.WriteLine($"Missing both coordinates: {pending.Count}. Partial coordinates for manual review: {partial}.");
Console.WriteLine("IDs (first 50): " + string.Join(", ", pending.Take(50).Select(item => item.Id)));
if (!apply)
{
    Console.WriteLine("Preview only. No geocoding requests or writes were made.");
    return 0;
}
var expectedText = args.FirstOrDefault(arg => arg.StartsWith("--expected-count=", StringComparison.OrdinalIgnoreCase))?
    .Split('=', 2)[1];
if (!int.TryParse(expectedText, out var expectedCount) || expectedCount != pending.Count)
{
    Console.Error.WriteLine("--apply requires --expected-count=<exact preview count>. No changes made.");
    return 1;
}
var endpoint = Environment.GetEnvironmentVariable("YERBUL_GEOCODER_ENDPOINT");
if (string.IsNullOrWhiteSpace(endpoint) || endpoint.Contains("nominatim.openstreetmap.org", StringComparison.OrdinalIgnoreCase))
{
    Console.Error.WriteLine("Bulk work requires YERBUL_GEOCODER_ENDPOINT pointing to an approved or self-hosted Nominatim-compatible service. No changes made.");
    return 1;
}
var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
{
    ["Geocoding:Endpoint"] = endpoint,
    ["Geocoding:UserAgent"] = Environment.GetEnvironmentVariable("YERBUL_GEOCODER_USER_AGENT")
}).Build();
using var http = new HttpClient();
using var cache = new MemoryCache(new MemoryCacheOptions());
var geocoder = new BusinessAddressGeocoder(http, cache, configuration);
var updated = 0;
var skipped = 0;
foreach (var business in pending)
{
    var outcome = await geocoder.GeocodeAsync(new BusinessAddress(
        business.Address, business.City, business.District, business.Neighborhood), CancellationToken.None);
    if (outcome.Location is null)
    {
        skipped++;
        Console.WriteLine($"{business.Id}: skipped ({outcome.Failure})");
        continue;
    }
    var affected = await connection.ExecuteAsync(@"
UPDATE Businesses SET Latitude = @Latitude, Longitude = @Longitude, UpdatedAt = GETUTCDATE()
WHERE Id = @Id AND Address = @Address AND UpdatedAt = @UpdatedAt
  AND Latitude IS NULL AND Longitude IS NULL", new
    {
        business.Id, business.Address, business.UpdatedAt,
        outcome.Location.Latitude, outcome.Location.Longitude
    });
    if (affected == 1) updated++;
    else skipped++;
    Console.WriteLine($"{business.Id}: {(affected == 1 ? "updated" : "changed since preview; skipped")}");
}
Console.WriteLine($"Updated: {updated}; skipped: {skipped}. Rerunning previews only remaining rows.");
return 0;

public class PendingBusiness
{
    public int Id { get; set; }
    public string Address { get; set; } = "";
    public DateTime UpdatedAt { get; set; }
    public string? City { get; set; }
    public string? District { get; set; }
    public string? Neighborhood { get; set; }
}

public sealed class SelectedBusiness : PendingBusiness
{
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public int? CityId { get; set; }
    public int? DistrictId { get; set; }
    public int? NeighborhoodId { get; set; }
}
