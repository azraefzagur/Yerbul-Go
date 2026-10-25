using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Caching.Memory;

namespace Yerbul.Web.Services;

public sealed record BusinessAddress(string StreetAddress, string? City, string? District, string? Neighborhood = null);
public sealed record BusinessGeocodeResult(decimal Latitude, decimal Longitude);
public sealed record BusinessGeocodeBounds(decimal South, decimal West, decimal North, decimal East);
public enum BusinessGeocodePrecision { None, Building, Street, Neighborhood, District }
public enum BusinessGeocodeFailure { None, Incomplete, NotFound, Ambiguous, Unavailable, RateLimited }
public sealed record BusinessGeocodeOutcome(BusinessGeocodeResult? Location, BusinessGeocodeFailure Failure,
    BusinessGeocodePrecision Precision = BusinessGeocodePrecision.None, BusinessGeocodeBounds? Bounds = null);

// OpenFreeMap supplies OSM tiles but no search API. Nominatim resolves addresses from the same OSM data.
public sealed class BusinessAddressGeocoder
{
    private static readonly SemaphoreSlim RequestGate = new(1, 1);
    private static DateTimeOffset _lastRequest;
    private static DateTimeOffset _rateLimitedUntil;
    private readonly HttpClient _http;
    private readonly IMemoryCache _cache;
    private readonly IConfiguration _configuration;
    private readonly ILogger<BusinessAddressGeocoder>? _logger;
    private readonly bool _development;

    public BusinessAddressGeocoder(HttpClient http, IMemoryCache cache, IConfiguration configuration,
        ILogger<BusinessAddressGeocoder>? logger = null, IHostEnvironment? environment = null)
    {
        _http = http;
        _cache = cache;
        _configuration = configuration;
        _logger = logger;
        _development = environment?.EnvironmentName == "Development";
        _http.Timeout = TimeSpan.FromSeconds(12);
    }

    public static string FailureMessage(BusinessGeocodeFailure failure) => failure switch
    {
        BusinessGeocodeFailure.Incomplete => "Adres çok kısa. İlçe, sokak ve bina numarası gibi ayrıntıları ekleyin veya haritadan pin seçin.",
        BusinessGeocodeFailure.Ambiguous => "Adres için kesin bir konum bulunamadı. Adresi tamamlayın veya haritadan pin seçin.",
        BusinessGeocodeFailure.NotFound => "Adres bulunamadı. Adresi kontrol edin veya haritadan pin seçin.",
        BusinessGeocodeFailure.RateLimited => "Adres hizmeti geçici olarak hız sınırına ulaştı. Daha sonra tekrar deneyin veya haritadan pin seçin.",
        _ => "Adres çözümleme hizmetine ulaşılamadı. Daha sonra tekrar deneyin veya haritadan pin seçin."
    };

    public async Task<BusinessGeocodeOutcome> GeocodeAsync(BusinessAddress address, CancellationToken cancellationToken)
    {
        var street = address.StreetAddress.Trim();
        if (street.Length < 8)
            return new(null, BusinessGeocodeFailure.Incomplete);
        var queries = BuildQueries(address);
        var openCageKey = _configuration["Geocoding:OpenCageApiKey"];
        var key = "business-geocode:" + (string.IsNullOrWhiteSpace(openCageKey) ? "nominatim:" : "opencage:") +
            string.Join("|", queries).ToUpperInvariant();
        if (_cache.TryGetValue(key, out BusinessGeocodeOutcome? cached) && cached is not null) return cached;

        await RequestGate.WaitAsync(cancellationToken);
        try
        {
            if (_cache.TryGetValue(key, out cached) && cached is not null) return cached;
            BusinessGeocodeOutcome result;
            if (!string.IsNullOrWhiteSpace(openCageKey))
            {
                result = await SearchOpenCageAsync(address, openCageKey, cancellationToken);
            }
            else
            {
                result = new(null, BusinessGeocodeFailure.NotFound);
                var sawAmbiguous = false;
                foreach (var query in queries)
                {
                    result = await SearchAsync(query, address, cancellationToken);
                    sawAmbiguous |= result.Failure == BusinessGeocodeFailure.Ambiguous;
                    if (result.Location is not null || result.Failure is BusinessGeocodeFailure.RateLimited or BusinessGeocodeFailure.Unavailable)
                        break;
                }
                if (result.Failure == BusinessGeocodeFailure.NotFound && sawAmbiguous)
                    result = new(null, BusinessGeocodeFailure.Ambiguous);
            }
            _cache.Set(key, result, result.Failure is BusinessGeocodeFailure.RateLimited or BusinessGeocodeFailure.Unavailable
                ? TimeSpan.FromSeconds(30)
                : TimeSpan.FromHours(24));
            return result;
        }
        catch (HttpRequestException ex) { _logger?.LogWarning(ex, "Geocoding provider unavailable"); return new(null, BusinessGeocodeFailure.Unavailable); }
        catch (JsonException ex) { _logger?.LogWarning(ex, "Geocoding provider returned invalid JSON"); return new(null, BusinessGeocodeFailure.Unavailable); }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new(null, BusinessGeocodeFailure.Unavailable);
        }
        finally { RequestGate.Release(); }
    }

    // A map preview may show a wider area, but only a building or a verified street is saveable.
    public async Task<BusinessGeocodeOutcome> ResolveForPinAsync(BusinessAddress address, CancellationToken cancellationToken,
        bool forceRefresh = false)
    {
        if (address.StreetAddress.Trim().Length < 8) return new(null, BusinessGeocodeFailure.Incomplete);
        if (string.IsNullOrWhiteSpace(address.City) || string.IsNullOrWhiteSpace(address.District))
            return new(null, BusinessGeocodeFailure.Incomplete);

        var street = ExtractStreet(address.StreetAddress);
        var neighborhood = !string.IsNullOrWhiteSpace(address.Neighborhood) ? address.Neighborhood :
            Regex.Match(address.StreetAddress, @"\b([\p{L}\p{N} .-]+?)\s+(?:Mahallesi|Mah\.?)\b",
                RegexOptions.IgnoreCase).Groups[1].Value;
        if (!string.IsNullOrWhiteSpace(neighborhood) && !Normalize(neighborhood).Contains("mahalle"))
            neighborhood += " Mahallesi";

        var cacheKey = "business-pin-nominatim:v3:" + string.Join('|', address.StreetAddress, address.City,
            address.District, neighborhood).ToUpperInvariant();
        if (!forceRefresh && _cache.TryGetValue(cacheKey, out BusinessGeocodeOutcome? cached) && cached is not null) return cached;
        await RequestGate.WaitAsync(cancellationToken);
        try
        {
            if (!forceRefresh && _cache.TryGetValue(cacheKey, out cached) && cached is not null) return cached;
            // This interactive flow deliberately uses Nominatim even when an OpenCage key exists.
            var exact = new BusinessGeocodeOutcome(null, BusinessGeocodeFailure.NotFound);
            var houseNumber = ExtractHouseNumber(address.StreetAddress);
            var fullQueries = houseNumber is not null && street is not null
                ? new[] { string.Join(", ", new[] { "No:" + houseNumber, street, neighborhood,
                    address.District, address.City }.Where(part => !string.IsNullOrWhiteSpace(part))),
                    BuildQueries(address)[0] }
                : BuildQueries(address);
            foreach (var query in fullQueries.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                exact = await SearchAsync(query, address, cancellationToken);
                if (exact.Location is not null || exact.Failure is BusinessGeocodeFailure.RateLimited or BusinessGeocodeFailure.Unavailable)
                    break;
            }
            if (exact.Location is null && exact.Failure is not (BusinessGeocodeFailure.RateLimited or BusinessGeocodeFailure.Unavailable)
                && houseNumber is not null && street is not null)
            {
                foreach (var variant in HouseNumberQueryVariants(houseNumber))
                {
                    var structuredStreet = variant + " " + street;
                    exact = await SearchAsync(structuredStreet, address, cancellationToken, structuredStreet);
                    if (exact.Location is not null || exact.Failure is BusinessGeocodeFailure.RateLimited or BusinessGeocodeFailure.Unavailable)
                        break;
                }
            }
            if (exact.Location is not null)
            {
                var building = exact with { Precision = BusinessGeocodePrecision.Building };
                _cache.Set(cacheKey, building, TimeSpan.FromHours(24));
                return building;
            }
            if (exact.Failure is BusinessGeocodeFailure.RateLimited or BusinessGeocodeFailure.Unavailable) return exact;
            BusinessGeocodeOutcome? result = null;
            if (street is not null)
            {
                var query = string.Join(", ", new[] { street, neighborhood,
                    address.District, address.City }.Where(part => !string.IsNullOrWhiteSpace(part)));
                result = await SearchAreaAsync(query, address, BusinessGeocodePrecision.Street,
                    street, neighborhood, cancellationToken);
            }
            if (street is not null && result?.Location is null &&
                result?.Failure is not (BusinessGeocodeFailure.RateLimited or BusinessGeocodeFailure.Unavailable))
            {
                var query = string.Join(", ", street, address.District, address.City);
                result = await SearchAreaAsync(query, address, BusinessGeocodePrecision.Street,
                    street, neighborhood, cancellationToken);
            }
            if (result?.Location is null && result?.Failure is not (BusinessGeocodeFailure.RateLimited or BusinessGeocodeFailure.Unavailable)
                && !string.IsNullOrWhiteSpace(neighborhood))
            {
                var query = string.Join(", ", neighborhood, address.District, address.City, "Türkiye");
                var area = await SearchAreaAsync(query, address, BusinessGeocodePrecision.Neighborhood,
                    null, neighborhood, cancellationToken);
                if (area.Failure is BusinessGeocodeFailure.RateLimited or BusinessGeocodeFailure.Unavailable)
                    return area;
                if (street is not null && area.Bounds is not null && area.Failure == BusinessGeocodeFailure.None)
                {
                    var streetQuery = string.Join(", ", street, address.District, address.City);
                    result = await SearchAreaAsync(streetQuery, address, BusinessGeocodePrecision.Street,
                        street, neighborhood, cancellationToken, area.Bounds);
                }
                if (result?.Location is null && result?.Failure is not (BusinessGeocodeFailure.RateLimited or BusinessGeocodeFailure.Unavailable))
                    result = area;
            }
            if (result?.Location is null && result?.Failure is not (BusinessGeocodeFailure.RateLimited or BusinessGeocodeFailure.Unavailable))
            {
                var query = string.Join(", ", address.District, address.City, "Türkiye");
                result = await SearchAreaAsync(query, address, BusinessGeocodePrecision.District,
                    null, null, cancellationToken);
            }
            result ??= new(null, BusinessGeocodeFailure.NotFound);
            if (_development && street is not null && result.Precision is not BusinessGeocodePrecision.Street)
                _logger?.LogInformation("Nominatim street not found/accepted: street={Street}, neighborhood={Neighborhood}, district={District}, city={City}, fallback={Precision}, failure={Failure}",
                    street, neighborhood, address.District, address.City, result.Precision, result.Failure);
            _cache.Set(cacheKey, result, result.Failure is BusinessGeocodeFailure.RateLimited or BusinessGeocodeFailure.Unavailable
                ? TimeSpan.FromSeconds(30) : TimeSpan.FromHours(24));
            return result;
        }
        catch (HttpRequestException ex) { _logger?.LogWarning(ex, "Nominatim pin preview unavailable"); return new(null, BusinessGeocodeFailure.Unavailable); }
        catch (JsonException ex) { _logger?.LogWarning(ex, "Nominatim pin preview returned invalid JSON"); return new(null, BusinessGeocodeFailure.Unavailable); }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new(null, BusinessGeocodeFailure.Unavailable);
        }
        finally { RequestGate.Release(); }
    }

    private async Task<BusinessGeocodeOutcome> SearchAreaAsync(string query, BusinessAddress requested,
        BusinessGeocodePrecision precision, string? street, string? neighborhood, CancellationToken cancellationToken,
        BusinessGeocodeBounds? neighborhoodBounds = null)
    {
        if (DateTimeOffset.UtcNow < _rateLimitedUntil) return new(null, BusinessGeocodeFailure.RateLimited);
        var wait = TimeSpan.FromMilliseconds(1100) - (DateTimeOffset.UtcNow - _lastRequest);
        if (wait > TimeSpan.Zero) await Task.Delay(wait, cancellationToken);
        var endpoint = _configuration["Geocoding:Endpoint"] ?? "https://nominatim.openstreetmap.org/search";
        var uri = endpoint + (endpoint.Contains('?') ? "&" : "?") +
            "format=jsonv2&addressdetails=1&countrycodes=tr&limit=5&dedupe=1&q=" + Uri.EscapeDataString(query);
        if (neighborhoodBounds is not null)
            uri += "&bounded=1&viewbox=" + string.Join(",", new[] { neighborhoodBounds.West,
                neighborhoodBounds.North, neighborhoodBounds.East, neighborhoodBounds.South }
                .Select(value => value.ToString(CultureInfo.InvariantCulture)));
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        if (_development) _logger?.LogInformation("Nominatim area query precision={Precision}, street={Street}, neighborhood={Neighborhood}, query={Query}, bounded={Bounded}",
            precision, street, neighborhood, query, neighborhoodBounds is not null);
        request.Headers.TryAddWithoutValidation("User-Agent", _configuration["Geocoding:UserAgent"] ??
            "YerBulGo/1.0 (+https://github.com/elifkoken/YerBulGo)");
        request.Headers.TryAddWithoutValidation("Accept-Language", "tr");
        _lastRequest = DateTimeOffset.UtcNow;
        using var response = await _http.SendAsync(request, cancellationToken);
        if ((int)response.StatusCode == 429)
        {
            _rateLimitedUntil = DateTimeOffset.UtcNow + (response.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(30));
            if (_development) _logger?.LogWarning("Nominatim area query rate limited query={Query}", query);
            return new(null, BusinessGeocodeFailure.RateLimited);
        }
        if (!response.IsSuccessStatusCode)
        {
            if (_development) _logger?.LogWarning("Nominatim area query provider error status={Status}, query={Query}",
                (int)response.StatusCode, query);
            return new(null, BusinessGeocodeFailure.Unavailable);
        }
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        if (document.RootElement.ValueKind != JsonValueKind.Array) return new(null, BusinessGeocodeFailure.Unavailable);
        if (_development) _logger?.LogInformation("Nominatim area response query={Query}, count={Count}",
            query, document.RootElement.GetArrayLength());
        var matches = new List<BusinessGeocodeOutcome>();
        foreach (var item in document.RootElement.EnumerateArray())
        {
            var accepted = TryAreaLocation(item, requested, precision, street, neighborhood, neighborhoodBounds,
                out var match, out var reason);
            if (accepted) matches.Add(match!);
            if (_development) _logger?.LogInformation("Nominatim area result query={Query}, category={Category}, type={Type}, road={Road}, place={Place}, accepted={Accepted}, reason={Reason}",
                query,
                item.TryGetProperty("category", out var logCategory) ? logCategory.GetString() : null,
                item.TryGetProperty("addresstype", out var logType) ? logType.GetString() : null,
                item.TryGetProperty("address", out var logAddress) && logAddress.TryGetProperty("road", out var logRoad)
                    ? logRoad.GetString() : null,
                item.TryGetProperty("display_name", out var logDisplay) ? logDisplay.GetString() : null,
                accepted, reason);
        }
        if (matches.Count == 0) return new(null, document.RootElement.GetArrayLength() == 0
            ? BusinessGeocodeFailure.NotFound : BusinessGeocodeFailure.Ambiguous);
        if (matches.Skip(1).Any(other => DistanceMeters(matches[0].Location!, other.Location!) >
                (precision == BusinessGeocodePrecision.Street ? 500 : 2000)))
            return new(null, BusinessGeocodeFailure.Ambiguous);
        return matches[0];
    }

    private static bool TryAreaLocation(JsonElement item, BusinessAddress requested,
        BusinessGeocodePrecision precision, string? street, string? neighborhood,
        BusinessGeocodeBounds? neighborhoodBounds, out BusinessGeocodeOutcome? result, out string reason)
    {
        result = null;
        reason = "Geçersiz koordinat veya ülke";
        if (!item.TryGetProperty("address", out var details) || details.ValueKind != JsonValueKind.Object ||
            !details.TryGetProperty("country_code", out var country) || country.GetString() != "tr" ||
            !item.TryGetProperty("lat", out var latValue) || !item.TryGetProperty("lon", out var lonValue) ||
            !decimal.TryParse(latValue.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var lat) ||
            !decimal.TryParse(lonValue.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var lon) ||
            lat is < 35 or > 43 || lon is < 25 or > 45) return false;
        reason = "İl veya ilçe eşleşmedi";
        if (!MatchesAdmin(details, requested.City, true) || !MatchesAdmin(details, requested.District, false)) return false;
        var type = item.TryGetProperty("addresstype", out var typeValue) ? typeValue.GetString() : null;
        var category = item.TryGetProperty("category", out var categoryValue) ? categoryValue.GetString() : null;
        if (precision == BusinessGeocodePrecision.Street)
        {
            reason = "Sonuç sokak/yol türünde değil";
            if (category != "highway" || type is not ("road" or "residential" or "pedestrian" or "service" or "living_street")) return false;
            reason = "Sokak bileşeni yok veya adı eşleşmedi";
            if (!details.TryGetProperty("road", out var road) || NormalizeStreet(road.GetString()) != NormalizeStreet(street)) return false;
            reason = "Mahalle eşleşmedi veya sonuç mahalle sınırları dışında";
            if (!(MatchesNeighborhood(details, neighborhood) || neighborhoodBounds is not null &&
                    lat >= neighborhoodBounds.South && lat <= neighborhoodBounds.North &&
                    lon >= neighborhoodBounds.West && lon <= neighborhoodBounds.East)) return false;
        }
        else if (precision == BusinessGeocodePrecision.Neighborhood)
        {
            reason = "Sonuç mahalle türünde değil veya mahalle eşleşmedi";
            if (category is not ("place" or "boundary") ||
                type is not ("neighbourhood" or "suburb" or "quarter" or "residential") ||
                !MatchesNeighborhood(details, neighborhood)) return false;
        }
        else
        {
            reason = "Sonuç ilçe türünde değil";
            if (category is not ("place" or "boundary") ||
                type is not ("county" or "city_district" or "district" or "municipality")) return false;
        }

        BusinessGeocodeBounds? bounds = null;
        if (item.TryGetProperty("boundingbox", out var box) && box.ValueKind == JsonValueKind.Array && box.GetArrayLength() == 4 &&
            decimal.TryParse(box[0].GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var south) &&
            decimal.TryParse(box[1].GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var north) &&
            decimal.TryParse(box[2].GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var west) &&
            decimal.TryParse(box[3].GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var east))
            bounds = new(south, west, north, east);
        result = new(new(lat, lon), BusinessGeocodeFailure.None, precision, bounds);
        reason = precision switch
        {
            BusinessGeocodePrecision.Street => "İl, ilçe, mahalle ve sokak eşleşti",
            BusinessGeocodePrecision.Neighborhood => "İl, ilçe ve mahalle eşleşti",
            _ => "İl ve ilçe eşleşti"
        };
        return true;
    }

    private static string? ExtractStreet(string address)
    {
        // Prefer a numbered road before a generic name: otherwise the generic regex can
        // swallow "Pamuklar Mahallesi" and turn it into part of "657. Sokak".
        var numbered = Regex.Match(address,
            @"\b\d+\s*\.?\s*(?:Sokak|Sok\.?|Caddesi|Cadde|Cad\.?|Bulvarı|Bulvar|Blv\.?)\b",
            RegexOptions.IgnoreCase);
        if (numbered.Success) return ExpandStreetAbbreviation(numbered.Value.Trim());
        var withoutNeighborhood = Regex.Replace(address,
            @"^.*?\b(?:Mahallesi|Mah\.?)\s*", "", RegexOptions.IgnoreCase);
        var named = Regex.Match(withoutNeighborhood,
            @"\b[\p{L}][\p{L}\p{N} .-]*?\s+(?:Sokak|Sok\.?|Caddesi|Cadde|Cad\.?|Bulvarı|Bulvar|Blv\.?)\b",
            RegexOptions.IgnoreCase);
        return named.Success ? ExpandStreetAbbreviation(named.Value.Trim()) : null;
    }

    private static string ExpandStreetAbbreviation(string street) =>
        Regex.Replace(Regex.Replace(Regex.Replace(street, @"\bSok\.?$", "Sokak", RegexOptions.IgnoreCase),
            @"\bCad\.?$", "Caddesi", RegexOptions.IgnoreCase), @"\bBlv\.?$", "Bulvarı", RegexOptions.IgnoreCase);

    private static string? ExtractHouseNumber(string address)
    {
        var match = Regex.Match(address,
            @"\b(?:No\.?|Numara)\s*[:\-]?\s*(\d+)(?:\s*[/\-]\s*([\p{L}\p{N}]+)|\s*([\p{L}])\b)?",
            RegexOptions.IgnoreCase);
        if (!match.Success) return null;
        var suffix = match.Groups[2].Success ? match.Groups[2].Value :
            match.Groups[3].Success ? match.Groups[3].Value : null;
        return match.Groups[1].Value + (suffix is null ? "" : "/" + suffix);
    }

    private static IReadOnlyList<string> HouseNumberQueryVariants(string number)
    {
        var slash = number.IndexOf('/');
        if (slash < 0) return new[] { number };
        var baseNumber = number[..slash];
        var suffix = number[(slash + 1)..];
        return new[] { baseNumber + "/" + suffix, baseNumber + suffix, baseNumber + " " + suffix };
    }

    private async Task<BusinessGeocodeOutcome> SearchOpenCageAsync(BusinessAddress address, string apiKey,
        CancellationToken cancellationToken)
    {
        var number = Regex.Match(address.StreetAddress,
            @"\b(?:No\.?|Numara)\s*[:\-]?\s*(\d+(?:\s*[/\-]\s*[\p{L}\p{N}]+)?)",
            RegexOptions.IgnoreCase);
        var street = Regex.Match(address.StreetAddress,
            @"\b(\d+\s*\.?\s*(?:Sokak|Sok\.?|Cadde|Caddesi|Cad\.?|Bulvarı|Bulvar|Blv\.?))\b",
            RegexOptions.IgnoreCase);
        var neighborhood = Regex.Match(address.StreetAddress,
            @"^\s*([\p{L}\p{N} .-]+?)\s+(?:Mahallesi|Mah\.?)\b", RegexOptions.IgnoreCase);
        var neighborhoodName = !string.IsNullOrWhiteSpace(address.Neighborhood) ? address.Neighborhood :
            neighborhood.Success ? neighborhood.Groups[1].Value.Trim() + " Mahallesi" : null;
        var query = number.Success && street.Success
            ? string.Join(", ", new[] { "No:" + number.Groups[1].Value.Replace(" ", ""), street.Groups[1].Value,
                neighborhoodName, address.District, address.City, "Türkiye" }.Where(value => !string.IsNullOrWhiteSpace(value)))
            : BuildQueries(address)[0];
        _logger?.LogInformation("OpenCage geocoding address={Address}, house={House}, street={Street}, neighborhood={Neighborhood}, district={District}, city={City}, query={Query}",
            address.StreetAddress, number.Success ? number.Groups[1].Value : null,
            street.Success ? street.Groups[1].Value : null, neighborhoodName, address.District, address.City, query);
        var uri = "https://api.opencagedata.com/geocode/v1/json?countrycode=tr&language=tr&limit=3&no_annotations=1&q=" +
            Uri.EscapeDataString(query) + "&key=" + Uri.EscapeDataString(apiKey);
        using var response = await _http.GetAsync(uri, cancellationToken);
        if ((int)response.StatusCode == 429) return new(null, BusinessGeocodeFailure.RateLimited);
        if (!response.IsSuccessStatusCode)
        {
            _logger?.LogWarning("OpenCage geocoding error status={Status}", (int)response.StatusCode);
            return new(null, BusinessGeocodeFailure.Unavailable);
        }
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        if (!document.RootElement.TryGetProperty("results", out var results) || results.ValueKind != JsonValueKind.Array)
            return new(null, BusinessGeocodeFailure.Unavailable);
        _logger?.LogInformation("OpenCage geocoding resultCount={Count}", results.GetArrayLength());
        var precise = new List<BusinessGeocodeResult>();
        foreach (var item in results.EnumerateArray())
        {
            if (item.TryGetProperty("components", out var components))
                _logger?.LogInformation("OpenCage result type={Type}, house={House}, road={Road}, formatted={Formatted}",
                    components.TryGetProperty("_type", out var type) ? type.GetString() : null,
                    components.TryGetProperty("house_number", out var house) ? house.GetString() : null,
                    components.TryGetProperty("road", out var road) ? road.GetString() : null,
                    item.TryGetProperty("formatted", out var formatted) ? formatted.GetString() : null);
            if (TryOpenCagePreciseLocation(item, address, number.Success ? number.Groups[1].Value : null,
                    street.Success ? street.Groups[1].Value : null, neighborhoodName, out var location))
                precise.Add(location!);
        }
        if (precise.Count == 0)
            return new(null, results.GetArrayLength() == 0 ? BusinessGeocodeFailure.NotFound : BusinessGeocodeFailure.Ambiguous);
        if (precise.Skip(1).Any(other => DistanceMeters(precise[0], other) > 150))
            return new(null, BusinessGeocodeFailure.Ambiguous);
        return new(precise[0], BusinessGeocodeFailure.None);
    }

    private static bool TryOpenCagePreciseLocation(JsonElement item, BusinessAddress requested,
        string? number, string? street, string? neighborhood, out BusinessGeocodeResult? location)
    {
        location = null;
        if (number is null || street is null ||
            !item.TryGetProperty("components", out var components) ||
            !components.TryGetProperty("_type", out var type) || type.GetString() != "building" ||
            !components.TryGetProperty("country_code", out var country) || country.GetString() != "tr" ||
            !components.TryGetProperty("house_number", out var house) ||
            NormalizeHouseNumber(house.GetString()) != NormalizeHouseNumber(number) ||
            !components.TryGetProperty("road", out var road) ||
            NormalizeStreet(road.GetString()) != NormalizeStreet(street) ||
            !item.TryGetProperty("geometry", out var point) ||
            !point.TryGetProperty("lat", out var latValue) || !point.TryGetProperty("lng", out var lonValue) ||
            !latValue.TryGetDecimal(out var lat) || !lonValue.TryGetDecimal(out var lon) ||
            lat is < 35 or > 43 || lon is < 25 or > 45) return false;
        var formatted = item.TryGetProperty("formatted", out var display) ? display.GetString() : null;
        if (!ContainsPlace(components, formatted, requested.City) ||
            !ContainsPlace(components, formatted, requested.District) ||
            !ContainsPlace(components, formatted, neighborhood)) return false;
        if (item.TryGetProperty("bounds", out var bounds) &&
            bounds.TryGetProperty("southwest", out var southwest) &&
            bounds.TryGetProperty("northeast", out var northeast) &&
            southwest.TryGetProperty("lat", out var south) && southwest.TryGetProperty("lng", out var west) &&
            northeast.TryGetProperty("lat", out var north) && northeast.TryGetProperty("lng", out var east) &&
            DistanceMeters(new(south.GetDecimal(), west.GetDecimal()),
                new(north.GetDecimal(), east.GetDecimal())) > 300) return false;
        location = new(lat, lon);
        return true;
    }

    private static IReadOnlyList<string> BuildQueries(BusinessAddress address)
    {
        var parts = address.StreetAddress.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .ToList();
        foreach (var place in new[] { address.Neighborhood, address.District, address.City, "Türkiye" })
        {
            if (string.IsNullOrWhiteSpace(place)) continue;
            var normalized = Normalize(place);
            var city = Normalize(address.City);
            if (parts.Any(part =>
            {
                var component = Normalize(part).Replace('/', ' ');
                return component == normalized || component.EndsWith(" " + normalized, StringComparison.Ordinal) ||
                    (!string.IsNullOrEmpty(city) && component.EndsWith(" " + normalized + " " + city, StringComparison.Ordinal));
            })) continue;
            parts.Add(place.Trim());
        }
        var primary = string.Join(", ", parts);
        var expanded = Regex.Replace(primary, @"(?<=\p{L})/(?=\p{L})", ", ");
        expanded = Regex.Replace(expanded, @"\bCad\.(?=\s|,|$)", "Caddesi", RegexOptions.IgnoreCase);
        expanded = Regex.Replace(expanded, @"\bSok\.(?=\s|,|$)", "Sokak", RegexOptions.IgnoreCase);
        expanded = Regex.Replace(expanded, @"\bMah\.(?=\s|,|$)", "Mahallesi", RegexOptions.IgnoreCase);
        // Nominatim accepts addresses in both directions; use one controlled fallback only.
        return primary == expanded
            ? new[] { primary, string.Join(", ", parts.AsEnumerable().Reverse()) }
            : new[] { primary, expanded };
    }

    private async Task<BusinessGeocodeOutcome> SearchAsync(string query, BusinessAddress address,
        CancellationToken cancellationToken, string? structuredStreet = null)
    {
        if (DateTimeOffset.UtcNow < _rateLimitedUntil)
            return new(null, BusinessGeocodeFailure.RateLimited);
        var wait = TimeSpan.FromMilliseconds(1100) - (DateTimeOffset.UtcNow - _lastRequest);
        if (wait > TimeSpan.Zero) await Task.Delay(wait, cancellationToken);
        var endpoint = _configuration["Geocoding:Endpoint"] ?? "https://nominatim.openstreetmap.org/search";
        var separator = endpoint.Contains('?') ? "&" : "?";
        var uri = endpoint + separator + "format=jsonv2&addressdetails=1&countrycodes=tr&limit=3&dedupe=1";
        uri += structuredStreet is null
            ? "&q=" + Uri.EscapeDataString(query)
            : "&street=" + Uri.EscapeDataString(structuredStreet) +
              "&city=" + Uri.EscapeDataString(address.City!) +
              "&county=" + Uri.EscapeDataString(address.District!) +
              "&state=" + Uri.EscapeDataString(address.City!);
        _logger?.LogInformation("Geocoding address={Address}, city={City}, district={District}, query={Query}, structured={Structured}",
            address.StreetAddress, address.City, address.District, query, structuredStreet is not null);
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.TryAddWithoutValidation("User-Agent", _configuration["Geocoding:UserAgent"] ??
            "YerBulGo/1.0 (+https://github.com/elifkoken/YerBulGo)");
        request.Headers.TryAddWithoutValidation("Accept-Language", "tr");
        _lastRequest = DateTimeOffset.UtcNow;
        using var response = await _http.SendAsync(request, cancellationToken);
        if ((int)response.StatusCode == 429)
        {
            var retryAfter = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(30);
            _rateLimitedUntil = DateTimeOffset.UtcNow + (retryAfter > TimeSpan.FromMinutes(5)
                ? TimeSpan.FromMinutes(5) : retryAfter);
            _logger?.LogWarning("Geocoding provider rate limited query={Query}", query);
            return new(null, BusinessGeocodeFailure.RateLimited);
        }
        if (!response.IsSuccessStatusCode)
        {
            _logger?.LogWarning("Geocoding provider error status={Status} query={Query}", (int)response.StatusCode, query);
            return new(null, BusinessGeocodeFailure.Unavailable);
        }
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        if (document.RootElement.ValueKind != JsonValueKind.Array)
            return new(null, BusinessGeocodeFailure.Unavailable);
        _logger?.LogInformation("Geocoding provider status={Status}, resultCount={Count}, query={Query}",
            (int)response.StatusCode, document.RootElement.GetArrayLength(), query);
        var precise = new List<BusinessGeocodeResult>();
        var anyResult = false;
        foreach (var item in document.RootElement.EnumerateArray())
        {
            anyResult = true;
            var accepted = TryPreciseLocation(item, address, out var location);
            if (accepted) precise.Add(location!);
            if (_development) _logger?.LogInformation(
                "Nominatim full-address result query={Query}, category={Category}, type={Type}, road={Road}, house={House}, place={Place}, accepted={Accepted}, reason={Reason}",
                query,
                item.TryGetProperty("category", out var category) ? category.GetString() : null,
                item.TryGetProperty("addresstype", out var type) ? type.GetString() : null,
                item.TryGetProperty("address", out var details) && details.TryGetProperty("road", out var road)
                    ? road.GetString() : null,
                item.TryGetProperty("address", out details) && details.TryGetProperty("house_number", out var house)
                    ? house.GetString() : null,
                item.TryGetProperty("display_name", out var display) ? display.GetString() : null,
                accepted, accepted ? "Bina numarası ve adres bileşenleri eşleşti" :
                    ExactRejectionReason(item, address));
        }
        if (!anyResult)
        {
            _logger?.LogInformation("Geocoding returned zero results for query={Query}", query);
            return new(null, BusinessGeocodeFailure.NotFound);
        }
        if (precise.Count == 0 || precise.Skip(1).Any(other => DistanceMeters(precise[0], other) > 150))
            return new(null, BusinessGeocodeFailure.Ambiguous);
        return new(precise[0], BusinessGeocodeFailure.None);
    }

    private static bool TryPreciseLocation(JsonElement item, BusinessAddress requested,
        out BusinessGeocodeResult? location)
    {
        location = null;
        if (item.ValueKind != JsonValueKind.Object ||
            !item.TryGetProperty("lat", out var latValue) || !item.TryGetProperty("lon", out var lonValue) ||
            !decimal.TryParse(latValue.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var lat) ||
            !decimal.TryParse(lonValue.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var lon) ||
            lat is < 35 or > 43 || lon is < 25 or > 45 ||
            !item.TryGetProperty("address", out var details) || details.ValueKind != JsonValueKind.Object ||
            !details.TryGetProperty("country_code", out var country) || country.GetString() != "tr") return false;

        var type = item.TryGetProperty("addresstype", out var typeValue) ? typeValue.GetString() : null;
        var category = item.TryGetProperty("category", out var categoryValue) ? categoryValue.GetString() : null;
        if (category == "highway") return false;
        if (type is "country" or "state" or "province" or "city" or "town" or "village" or
            "county" or "municipality" or "suburb" or "neighbourhood" or "road" or "residential" or "postcode") return false;
        if (!item.TryGetProperty("boundingbox", out var box) || box.ValueKind != JsonValueKind.Array ||
            box.GetArrayLength() != 4 ||
            !decimal.TryParse(box[0].GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var south) ||
            !decimal.TryParse(box[1].GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var north) ||
            !decimal.TryParse(box[2].GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var west) ||
            !decimal.TryParse(box[3].GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var east) ||
            DistanceMeters(new(south, west), new(north, east)) > 300) return false;

        if (!MatchesAdmin(details, requested.City, true) ||
            !MatchesAdmin(details, requested.District, false)) return false;
        var number = ExtractHouseNumber(requested.StreetAddress);
        if (number is null || !details.TryGetProperty("house_number", out var house) ||
            NormalizeHouseNumber(house.GetString()) != NormalizeHouseNumber(number)) return false;
        var street = Regex.Match(requested.StreetAddress,
            @"\b(\d+\s*\.?\s*(?:Sokak|Sok\.?|Cadde|Caddesi|Cad\.?|Bulvarı|Bulvar|Blv\.?))\b",
            RegexOptions.IgnoreCase);
        if (street.Success && (!details.TryGetProperty("road", out var road) ||
            NormalizeStreet(road.GetString()) != NormalizeStreet(street.Groups[1].Value))) return false;
        var neighborhood = requested.Neighborhood;
        if (string.IsNullOrWhiteSpace(neighborhood))
        {
            var parsed = Regex.Match(requested.StreetAddress,
                @"^\s*([\p{L}\p{N} .-]+?)\s+(?:Mahallesi|Mah\.?)\b", RegexOptions.IgnoreCase);
            if (parsed.Success) neighborhood = parsed.Groups[1].Value;
        }
        if (!MatchesNeighborhood(details, neighborhood)) return false;

        location = new(lat, lon);
        return true;
    }

    private static string ExactRejectionReason(JsonElement item, BusinessAddress requested)
    {
        var expected = ExtractHouseNumber(requested.StreetAddress);
        if (expected is null) return "Adres bina numarası içermiyor";
        if (!item.TryGetProperty("address", out var details) || details.ValueKind != JsonValueKind.Object ||
            !details.TryGetProperty("house_number", out var house))
            return "Sağlayıcı bina numarası döndürmedi; yol/bölge sonucu kesin bina olarak kullanılamaz";
        if (NormalizeHouseNumber(house.GetString()) != NormalizeHouseNumber(expected))
            return "Bina numarası eşleşmedi; yalnızca ana numara veya farklı kapı eki kabul edilmez";
        return "Sokak, mahalle, il/ilçe, sonuç türü veya bina sınırları doğrulanamadı";
    }

    private static bool ContainsPlace(JsonElement details, string? display, string? place)
    {
        if (string.IsNullOrWhiteSpace(place)) return true;
        var normalized = Normalize(place);
        return details.EnumerateObject().Any(property => property.Value.ValueKind == JsonValueKind.String &&
            Normalize(property.Value.GetString()).Contains(normalized, StringComparison.Ordinal)) ||
            Normalize(display).Contains(normalized, StringComparison.Ordinal);
    }

    private static bool MatchesAdmin(JsonElement details, string? place, bool city)
    {
        if (string.IsNullOrWhiteSpace(place)) return false;
        var expected = Normalize(place).Replace(" ili", "").Replace(" ilcesi", "").Trim();
        var keys = city
            ? new[] { "province", "state", "city" }
            : new[] { "state_district", "county", "city_district", "district", "municipality", "town", "suburb" };
        return keys.Any(key => details.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String &&
            Normalize(value.GetString()).Replace(" ili", "").Replace(" ilcesi", "").Trim() == expected);
    }

    private static bool MatchesNeighborhood(JsonElement details, string? neighborhood)
    {
        if (string.IsNullOrWhiteSpace(neighborhood)) return true;
        var expected = Normalize(neighborhood).Replace(" mahallesi", "").Replace(" mahalle", "").Trim();
        foreach (var name in new[] { "neighbourhood", "suburb", "quarter", "residential" })
        {
            if (!details.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String) continue;
            var actual = Normalize(value.GetString()).Replace(" mahallesi", "").Replace(" mahalle", "").Trim();
            if (actual == expected) return true;
        }
        return false;
    }

    private static string Normalize(string? value)
    {
        var decomposed = (value ?? "").Trim().ToLower(new CultureInfo("tr-TR"))
            .Replace('ı', 'i').Normalize(NormalizationForm.FormD);
        return new string(decomposed.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
    }

    private static string NormalizeHouseNumber(string? value) =>
        Regex.Replace(Normalize(value), @"[^\p{L}\p{N}]", "");

    private static string NormalizeStreet(string? value) =>
        Regex.Replace(Normalize(value), @"[^\p{L}\p{N}]", "");

    private static double DistanceMeters(BusinessGeocodeResult first, BusinessGeocodeResult second)
    {
        var lat = (double)(second.Latitude - first.Latitude) * Math.PI / 180;
        var lon = (double)(second.Longitude - first.Longitude) * Math.PI / 180;
        var a = Math.Pow(Math.Sin(lat / 2), 2) +
            Math.Cos((double)first.Latitude * Math.PI / 180) *
            Math.Cos((double)second.Latitude * Math.PI / 180) * Math.Pow(Math.Sin(lon / 2), 2);
        return 6371008.8 * 2 * Math.Asin(Math.Sqrt(Math.Clamp(a, 0, 1)));
    }
}
