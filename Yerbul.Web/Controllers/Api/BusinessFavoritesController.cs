using System.Security.Claims;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Yerbul.Infrastructure.Data;

namespace Yerbul.Web.Controllers.Api;

public sealed class FavoriteBusinessDto
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public int? CategoryId { get; set; }
    public string? Address { get; set; }
    public string? CoverImagePath { get; set; }
    public string? LogoPath { get; set; }
    public TimeSpan? OpenTime { get; set; }
    public TimeSpan? CloseTime { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
}

[ApiController]
[Authorize]
[Route("api/me/favorites/businesses")]
public sealed class BusinessFavoritesController(IDbConnectionFactory connections) : ControllerBase
{
    private int? UserId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id)
        ? id : null;

    [HttpGet]
    public async Task<IActionResult> List()
    {
        if (UserId is not int userId) return Unauthorized();
        using var connection = connections.CreateConnection();
        var businesses = await connection.QueryAsync<FavoriteBusinessDto>(@"
            SELECT b.Id, b.Name, b.CategoryId, b.Address, b.CoverImagePath,
                   b.LogoPath, b.OpenTime, b.CloseTime, b.Latitude, b.Longitude
            FROM Favorites f
            JOIN Businesses b ON b.Id = f.BusinessId
            WHERE f.UserId = @UserId AND b.IsActive = 1 AND b.IsApproved = 1
            ORDER BY f.CreatedAt DESC", new { UserId = userId });
        return Ok(businesses);
    }

    [HttpPost("{businessId:int}")]
    public async Task<IActionResult> Add(int businessId)
    {
        if (UserId is not int userId) return Unauthorized();
        if (businessId <= 0) return BadRequest();
        using var connection = connections.CreateConnection();
        var affected = await connection.ExecuteAsync(@"
            INSERT INTO Favorites (UserId, BusinessId, CreatedAt)
            SELECT @UserId, b.Id, GETUTCDATE()
            FROM Businesses b
            WHERE b.Id = @BusinessId AND b.IsActive = 1 AND b.IsApproved = 1
              AND NOT EXISTS (SELECT 1 FROM Favorites f WITH (UPDLOCK, HOLDLOCK)
                              WHERE f.UserId = @UserId AND f.BusinessId = b.Id)",
            new { UserId = userId, BusinessId = businessId });
        if (affected == 0)
        {
            var visible = await connection.ExecuteScalarAsync<bool>(@"
                SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM Businesses
                    WHERE Id = @BusinessId AND IsActive = 1 AND IsApproved = 1)
                    THEN 1 ELSE 0 END AS bit)", new { BusinessId = businessId });
            if (!visible) return NotFound();
        }
        return Ok(new { businessId, saved = true });
    }

    [HttpDelete("{businessId:int}")]
    public async Task<IActionResult> Remove(int businessId)
    {
        if (UserId is not int userId) return Unauthorized();
        using var connection = connections.CreateConnection();
        await connection.ExecuteAsync("DELETE FROM Favorites WHERE UserId = @UserId AND BusinessId = @BusinessId",
            new { UserId = userId, BusinessId = businessId });
        return Ok(new { businessId, saved = false });
    }
}
