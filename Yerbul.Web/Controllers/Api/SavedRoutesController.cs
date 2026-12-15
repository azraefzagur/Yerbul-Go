using System.Security.Claims;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Yerbul.Infrastructure.Data;

namespace Yerbul.Web.Controllers.Api;

public sealed class SaveRouteRequest
{
    public string? Name { get; set; }
    public int[]? BusinessIds { get; set; }
}

public sealed class SavedRouteDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int StopCount { get; set; }
}

public sealed class SavedRouteStopDto
{
    public int Id { get; set; }
    public string SavedName { get; set; } = string.Empty;
    public string? Name { get; set; }
    public string? Address { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public bool IsAvailable { get; set; }
    public int SortOrder { get; set; }
}

[ApiController]
[Authorize]
[Route("api/me/routes")]
public sealed class SavedRoutesController(IDbConnectionFactory connections) : ControllerBase
{
    private int? UserId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id)
        ? id : null;

    [HttpGet]
    public async Task<IActionResult> List()
    {
        if (UserId is not int userId) return Unauthorized();
        using var connection = connections.CreateConnection();
        var routes = await connection.QueryAsync<SavedRouteDto>(@"
            SELECT r.Id, r.Name, r.CreatedAt, r.UpdatedAt, COUNT(s.Id) AS StopCount
            FROM SavedRoutes r LEFT JOIN SavedRouteStops s ON s.RouteId = r.Id
            WHERE r.UserId = @UserId
            GROUP BY r.Id, r.Name, r.CreatedAt, r.UpdatedAt
            ORDER BY r.UpdatedAt DESC", new { UserId = userId });
        return Ok(routes);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        if (UserId is not int userId) return Unauthorized();
        using var connection = connections.CreateConnection();
        var route = await connection.QuerySingleOrDefaultAsync<SavedRouteDto>(@"
            SELECT Id, Name, CreatedAt, UpdatedAt FROM SavedRoutes
            WHERE Id = @Id AND UserId = @UserId", new { Id = id, UserId = userId });
        if (route is null) return NotFound();
        var stops = await connection.QueryAsync<SavedRouteStopDto>(@"
            SELECT s.BusinessId AS Id, s.BusinessNameSnapshot AS SavedName,
                   CASE WHEN b.IsActive = 1 AND b.IsApproved = 1 THEN b.Name ELSE NULL END AS Name,
                   CASE WHEN b.IsActive = 1 AND b.IsApproved = 1 THEN b.Address ELSE NULL END AS Address,
                   CASE WHEN b.IsActive = 1 AND b.IsApproved = 1 THEN b.Latitude ELSE NULL END AS Latitude,
                   CASE WHEN b.IsActive = 1 AND b.IsApproved = 1 THEN b.Longitude ELSE NULL END AS Longitude,
                   CASE WHEN b.IsActive = 1 AND b.IsApproved = 1 THEN 1 ELSE 0 END AS IsAvailable,
                   s.SortOrder
            FROM SavedRouteStops s
            LEFT JOIN Businesses b ON b.Id = s.BusinessId
            WHERE s.RouteId = @Id
            ORDER BY s.SortOrder", new { Id = id });
        return Ok(new { route.Id, route.Name, route.CreatedAt, route.UpdatedAt, Stops = stops });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] SaveRouteRequest request)
    {
        if (UserId is not int userId) return Unauthorized();
        var validation = Validate(request);
        if (validation is not null) return BadRequest(new { Message = validation });
        using var connection = connections.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        if (!await AllVisible(connection, transaction, request.BusinessIds!))
            return BadRequest(new { Message = "Duraklardan biri artık kullanılamıyor." });
        var id = await connection.QuerySingleAsync<int>(@"
            INSERT INTO SavedRoutes (UserId, Name) OUTPUT INSERTED.Id VALUES (@UserId, @Name)",
            new { UserId = userId, Name = request.Name!.Trim() }, transaction);
        await InsertStops(connection, transaction, id, request.BusinessIds!);
        transaction.Commit();
        return CreatedAtAction(nameof(Get), new { id }, new { id });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] SaveRouteRequest request)
    {
        if (UserId is not int userId) return Unauthorized();
        var validation = Validate(request);
        if (validation is not null) return BadRequest(new { Message = validation });
        using var connection = connections.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        var updated = await connection.ExecuteAsync(@"
            UPDATE SavedRoutes SET Name = @Name, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND UserId = @UserId",
            new { Id = id, UserId = userId, Name = request.Name!.Trim() }, transaction);
        if (updated == 0) return NotFound();
        if (!await AllVisible(connection, transaction, request.BusinessIds!))
            return BadRequest(new { Message = "Duraklardan biri artık kullanılamıyor." });
        await connection.ExecuteAsync("DELETE FROM SavedRouteStops WHERE RouteId = @Id", new { Id = id }, transaction);
        await InsertStops(connection, transaction, id, request.BusinessIds!);
        transaction.Commit();
        return Ok(new { id });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (UserId is not int userId) return Unauthorized();
        using var connection = connections.CreateConnection();
        var deleted = await connection.ExecuteAsync(
            "DELETE FROM SavedRoutes WHERE Id = @Id AND UserId = @UserId", new { Id = id, UserId = userId });
        return deleted == 0 ? NotFound() : NoContent();
    }

    private static string? Validate(SaveRouteRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 100)
            return "Rota adı 1–100 karakter olmalıdır.";
        if (request.BusinessIds is not { Length: >= 1 and <= 10 } ids || ids.Any(id => id <= 0) || ids.Distinct().Count() != ids.Length)
            return "Rota 1–10 farklı işletme içermelidir.";
        return null;
    }

    private static async Task<bool> AllVisible(System.Data.IDbConnection connection,
        System.Data.IDbTransaction transaction, int[] ids)
    {
        var count = await connection.ExecuteScalarAsync<int>(@"
            SELECT COUNT(*) FROM Businesses WHERE Id IN @Ids AND IsActive = 1 AND IsApproved = 1",
            new { Ids = ids }, transaction);
        return count == ids.Length;
    }

    private static async Task InsertStops(System.Data.IDbConnection connection,
        System.Data.IDbTransaction transaction, int routeId, int[] ids)
    {
        for (var index = 0; index < ids.Length; index++)
        {
            await connection.ExecuteAsync(@"
                INSERT INTO SavedRouteStops (RouteId, BusinessId, BusinessNameSnapshot, SortOrder)
                SELECT @RouteId, Id, Name, @SortOrder FROM Businesses WHERE Id = @BusinessId",
                new { RouteId = routeId, BusinessId = ids[index], SortOrder = index }, transaction);
        }
    }
}
