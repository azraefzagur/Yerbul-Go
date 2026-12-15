using System.Globalization;
using System.Text.Json;

namespace Yerbul.Web.Services;

public sealed record RoutingPoint(decimal Latitude, decimal Longitude);
public sealed record RoutingResult(bool Available, string? Reason = null,
    double? DistanceMeters = null, double? DurationSeconds = null, JsonElement? Coordinates = null);

public interface IRoutingProvider
{
    Task<RoutingResult> GetDrivingRouteAsync(IReadOnlyList<RoutingPoint> stops, CancellationToken cancellationToken);
}

public sealed class OsrmRoutingProvider(IHttpClientFactory clients, IConfiguration configuration) : IRoutingProvider
{
    public async Task<RoutingResult> GetDrivingRouteAsync(IReadOnlyList<RoutingPoint> stops,
        CancellationToken cancellationToken)
    {
        var baseUrl = configuration["Routing:OsrmBaseUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl)) return new(false, "not_configured");
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var endpoint) ||
            endpoint.Scheme is not ("http" or "https")) return new(false, "invalid_configuration");
        var coordinates = string.Join(';', stops.Select(stop =>
            $"{stop.Longitude.ToString(CultureInfo.InvariantCulture)},{stop.Latitude.ToString(CultureInfo.InvariantCulture)}"));
        var url = $"{baseUrl.TrimEnd('/')}/route/v1/driving/{coordinates}?overview=full&geometries=geojson&steps=false";
        try
        {
            using var response = await clients.CreateClient("RoutePreview").GetAsync(url, cancellationToken);
            if (!response.IsSuccessStatusCode) return new(false, "provider_error");
            using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken),
                cancellationToken: cancellationToken);
            var root = document.RootElement;
            if (!root.TryGetProperty("code", out var code) || code.GetString() != "Ok" ||
                !root.TryGetProperty("routes", out var routes) || routes.GetArrayLength() == 0)
                return new(false, "no_route");
            var route = routes[0];
            var distance = route.GetProperty("distance").GetDouble();
            var duration = route.GetProperty("duration").GetDouble();
            var geometry = route.GetProperty("geometry").GetProperty("coordinates");
            if (!double.IsFinite(distance) || distance < 0 || !double.IsFinite(duration) || duration < 0 ||
                geometry.ValueKind != JsonValueKind.Array || geometry.GetArrayLength() < 2 ||
                geometry.EnumerateArray().Any(point => point.ValueKind != JsonValueKind.Array ||
                    point.GetArrayLength() < 2 || point[0].ValueKind != JsonValueKind.Number ||
                    point[1].ValueKind != JsonValueKind.Number ||
                    !double.IsFinite(point[0].GetDouble()) || !double.IsFinite(point[1].GetDouble()) ||
                    Math.Abs(point[0].GetDouble()) > 180 || Math.Abs(point[1].GetDouble()) > 90))
                return new(false, "no_route");
            return new(true, DistanceMeters: distance, DurationSeconds: duration,
                Coordinates: geometry.Clone());
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return new(false, "provider_error");
        }
    }
}
