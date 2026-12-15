using System.Security.Claims;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Yerbul.Application.Services;
using Yerbul.Infrastructure.Data;

namespace Yerbul.Web.Controllers.Api;

[ApiController]
[Authorize]
[Route("api/business-plus/me")]
public sealed class BusinessPlusController(IDbConnectionFactory connections,
    SubscriptionEntitlementService entitlements) : ControllerBase
{
    private int? UserId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ??
        User.FindFirstValue("sub"), out var id) ? id : null;

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        if (UserId is not int userId) return Unauthorized();
        using var connection = connections.CreateConnection();
        var business = await connection.QuerySingleOrDefaultAsync<OwnedBusiness>(
            "SELECT Id, Name, IsActive, IsApproved FROM dbo.Businesses WHERE OwnerUserId = @UserId",
            new { UserId = userId });
        if (business is null) return NotFound(new { Message = "İşletme bulunamadı." });
        var active = await entitlements.HasPlusAsync(business.Id, HttpContext.RequestAborted);
        var period = await connection.QueryFirstOrDefaultAsync<PlusPeriod>(@"
            SELECT TOP (1) s.StartsAtUtc, s.ExpiresAtUtc, s.CancelAtPeriodEnd
            FROM dbo.BusinessSubscriptions s JOIN dbo.SubscriptionPlans p ON p.Id = s.PlanId
            WHERE s.BusinessId = @BusinessId AND p.Code = N'plus'
              AND s.Status IN (N'active', N'scheduled') AND s.CancelledAtUtc IS NULL
              AND s.StartsAtUtc <= SYSUTCDATETIME() AND SYSUTCDATETIME() < s.ExpiresAtUtc
            ORDER BY s.ExpiresAtUtc DESC", new { BusinessId = business.Id });
        var pending = await connection.QueryFirstOrDefaultAsync<PlusRequest>(@"
            SELECT TOP (1) Id, Status, CreatedAtUtc, AdminNote
            FROM dbo.BusinessPlusRequests WHERE BusinessId = @BusinessId
            ORDER BY CreatedAtUtc DESC, Id DESC", new { BusinessId = business.Id });
        return Ok(new { business.Id, business.Name, business.IsActive, business.IsApproved,
            IsPlus = active,
            StartsAtUtc = period is null ? (DateTime?)null : DateTime.SpecifyKind(period.StartsAtUtc, DateTimeKind.Utc),
            ExpiresAtUtc = period is null ? (DateTime?)null : DateTime.SpecifyKind(period.ExpiresAtUtc, DateTimeKind.Utc),
            period?.CancelAtPeriodEnd, Request = pending });
    }

    [HttpPost("request")]
    public async Task<IActionResult> RequestPlus()
    {
        if (UserId is not int userId) return Unauthorized();
        using var connection = connections.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        var business = await connection.QuerySingleOrDefaultAsync<OwnedBusiness>(@"
            SELECT Id, Name, IsActive, IsApproved FROM dbo.Businesses WITH (UPDLOCK)
            WHERE OwnerUserId = @UserId", new { UserId = userId }, transaction);
        if (business is null) return NotFound(new { Message = "İşletme bulunamadı." });
        if (!business.IsActive || !business.IsApproved)
            return Conflict(new { Message = "Premium başvurusu için işletmenin yayında ve onaylı olması gerekir." });
        var alreadyPlus = await connection.ExecuteScalarAsync<bool>(@"
            SELECT CAST(CASE WHEN EXISTS (
                SELECT 1 FROM dbo.BusinessSubscriptions s JOIN dbo.SubscriptionPlans p ON p.Id = s.PlanId
                WHERE s.BusinessId = @BusinessId AND p.Code = N'plus' AND p.IsActive = 1
                  AND s.Status IN (N'active', N'scheduled') AND s.CancelledAtUtc IS NULL
                  AND s.StartsAtUtc <= SYSUTCDATETIME() AND SYSUTCDATETIME() < s.ExpiresAtUtc
            ) THEN 1 ELSE 0 END AS bit)", new { BusinessId = business.Id }, transaction);
        if (alreadyPlus) return Conflict(new { Message = "Premium üyeliği zaten etkin." });
        var pendingId = await connection.ExecuteScalarAsync<long?>(@"
            SELECT Id FROM dbo.BusinessPlusRequests WHERE BusinessId = @BusinessId AND Status = N'pending'",
            new { BusinessId = business.Id }, transaction);
        if (pendingId is not null) return Ok(new { Id = pendingId.Value, Status = "pending" });
        try
        {
            var id = await connection.QuerySingleAsync<long>(@"
                INSERT dbo.BusinessPlusRequests (BusinessId, Status)
                OUTPUT INSERTED.Id VALUES (@BusinessId, N'pending')",
                new { BusinessId = business.Id }, transaction);
            transaction.Commit();
            return Ok(new { Id = id, Status = "pending" });
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return Conflict(new { Message = "Bekleyen bir Premium başvurusu var." });
        }
    }

    private sealed class OwnedBusiness
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public bool IsApproved { get; set; }
    }
    private sealed class PlusPeriod
    {
        public DateTime StartsAtUtc { get; set; }
        public DateTime ExpiresAtUtc { get; set; }
        public bool CancelAtPeriodEnd { get; set; }
    }
    private sealed class PlusRequest
    {
        public long Id { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAtUtc { get; set; }
        public string? AdminNote { get; set; }
    }
}
