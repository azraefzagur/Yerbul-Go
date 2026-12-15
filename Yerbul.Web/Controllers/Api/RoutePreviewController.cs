using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Yerbul.Infrastructure.Data;
using Yerbul.Web.Services;

namespace Yerbul.Web.Controllers.Api;

public sealed class RoutePreviewRequest
{
    public int[]? BusinessIds { get; set; }
    public string? Mode { get; set; }
}

[ApiController]
[Authorize]
[Route("api/routes/preview")]
public sealed class RoutePreviewController(IDbConnectionFactory connections, IRoutingProvider provider) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Preview([FromBody] RoutePreviewRequest request)
    {
        var ids = request.BusinessIds;
        if (ids is not { Length: >= 2 and <= 10 } || ids.Distinct().Count() != ids.Length || ids.Any(id => id <= 0))
            return BadRequest(new { Message = "2–10 farklı durak seçin." });
        if (request.Mode != "driving")
            return BadRequest(new { Message = "Bu sağlayıcı yalnızca araç rotasını destekliyor." });
        using var connection = connections.CreateConnection();
        var rows = (await connection.QueryAsync<RoutePoint>(@"
            SELECT Id, Latitude, Longitude FROM Businesses
            WHERE Id IN @Ids AND IsActive = 1 AND IsApproved = 1",
            new { Ids = ids })).ToDictionary(row => row.Id);
        if (ids.Any(id => !rows.TryGetValue(id, out var point) ||
                          point.Latitude is not >= -90 and <= 90 || point.Longitude is not >= -180 and <= 180))
            return UnprocessableEntity(new { Message = "Duraklardan biri konumsuz veya artık kullanılamıyor." });

        try
        {
            var result = await provider.GetDrivingRouteAsync(ids.Select(id =>
                new RoutingPoint(rows[id].Latitude!.Value, rows[id].Longitude!.Value)).ToList(),
                HttpContext.RequestAborted);
            return Ok(new { result.Available, result.Reason, mode = "driving",
                result.DistanceMeters, result.DurationSeconds, result.Coordinates });
        }
        catch (OperationCanceledException) when (HttpContext.RequestAborted.IsCancellationRequested)
        {
            return new EmptyResult();
        }
    }

    private sealed class RoutePoint
    {
        public int Id { get; set; }
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }
    }
}
