using System.Security.Claims;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Yerbul.Infrastructure.Data;
using Yerbul.Web.Services;

namespace Yerbul.Web.Controllers.Api;

[ApiController]
[Route("api/business-features")]
public sealed class BusinessFeaturesController(IDbConnectionFactory connections) : ControllerBase
{
    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Mine()
    {
        var userId = CurrentUserId();
        if (userId is null) return Unauthorized();
        using var connection = connections.CreateConnection();
        var json = await connection.QuerySingleOrDefaultAsync<string>(
            "SELECT Amenities FROM Businesses WHERE OwnerUserId = @UserId", new { UserId = userId });
        return Ok(BusinessFeatures.Parse(json));
    }

    [Authorize]
    [HttpPut("me")]
    public async Task<IActionResult> UpdateMine([FromBody] Dictionary<string, bool?> changes)
    {
        var userId = CurrentUserId();
        if (userId is null) return Unauthorized();
        if (changes.Count != BusinessFeatures.Keys.Length ||
            changes.Keys.Any(key => !BusinessFeatures.Keys.Contains(key)))
            return BadRequest(new { Message = "Altı işletme özelliğini var, yok veya belirtilmemiş olarak gönderin." });
        using var connection = connections.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        var json = await connection.QuerySingleOrDefaultAsync<string>(
            "SELECT Amenities FROM Businesses WITH (UPDLOCK) WHERE OwnerUserId = @UserId",
            new { UserId = userId }, transaction);
        var exists = await connection.ExecuteScalarAsync<bool>(
            "SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM Businesses WHERE OwnerUserId = @UserId) THEN 1 ELSE 0 END AS bit)",
            new { UserId = userId }, transaction);
        if (!exists) return NotFound();
        var merged = BusinessFeatures.Merge(json, changes);
        var updatedAt = await connection.QuerySingleAsync<DateTime>(@"
            UPDATE Businesses SET Amenities = @Amenities, UpdatedAt = SYSUTCDATETIME()
            OUTPUT INSERTED.UpdatedAt
            WHERE OwnerUserId = @UserId", new { Amenities = merged, UserId = userId }, transaction);
        transaction.Commit();
        return Ok(new { Features = BusinessFeatures.Parse(merged), UpdatedAt = updatedAt });
    }

    [HttpGet("{businessId:int}")]
    public async Task<IActionResult> Public(int businessId)
    {
        using var connection = connections.CreateConnection();
        var json = await connection.QuerySingleOrDefaultAsync<string>(@"
            SELECT Amenities FROM Businesses WHERE Id = @BusinessId AND IsActive = 1 AND IsApproved = 1",
            new { BusinessId = businessId });
        var visible = await connection.ExecuteScalarAsync<bool>(@"
            SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM Businesses
                WHERE Id = @BusinessId AND IsActive = 1 AND IsApproved = 1) THEN 1 ELSE 0 END AS bit)",
            new { BusinessId = businessId });
        return visible ? Ok(BusinessFeatures.Parse(json)) : NotFound();
    }

    private int? CurrentUserId() => int.TryParse(
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : null;
}
