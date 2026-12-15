using System.Security.Claims;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Yerbul.Infrastructure.Data;

namespace Yerbul.Web.Controllers.Api;

[ApiController]
[Authorize(Roles = "user")]
[Route("api/user-premium/me")]
public sealed class UserPremiumController(IDbConnectionFactory connections) : ControllerBase
{
    private int? UserId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ??
        User.FindFirstValue("sub"), out var id) ? id : null;

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Get()
    {
        if (UserId is not int userId) return Unauthorized();
        using var connection = connections.CreateConnection();
        var eligible = await connection.ExecuteScalarAsync<bool>("""
            SELECT CAST(CASE WHEN EXISTS (
                SELECT 1 FROM dbo.Users u JOIN dbo.Profiles p ON p.UserId = u.Id
                WHERE u.Id = @UserId AND u.IsActive = 1 AND u.Role = N'user'
                  AND p.AccountType = N'individual'
            ) THEN 1 ELSE 0 END AS bit)
            """, new { UserId = userId });
        if (!eligible) return Forbid();
        var period = await connection.QueryFirstOrDefaultAsync<PremiumPeriod>("""
            SELECT TOP (1) s.StartsAtUtc, s.ExpiresAtUtc
            FROM dbo.UserPremiumSubscriptions s
            JOIN dbo.SubscriptionPlans p ON p.Id = s.PlanId
            WHERE s.UserId = @UserId AND p.Code = N'user_premium' AND p.IsActive = 1
              AND s.Status = N'active' AND s.CancelledAtUtc IS NULL
              AND s.StartsAtUtc <= SYSUTCDATETIME() AND SYSUTCDATETIME() < s.ExpiresAtUtc
            ORDER BY s.ExpiresAtUtc DESC
            """, new { UserId = userId });
        var request = await connection.QueryFirstOrDefaultAsync<PremiumRequest>("""
            SELECT TOP (1) Id, Status, CreatedAtUtc, AdminNote
            FROM dbo.UserPremiumRequests WHERE UserId = @UserId
            ORDER BY CreatedAtUtc DESC, Id DESC
            """, new { UserId = userId });
        return Ok(new {
            IsPremium = period is not null,
            IsActive = true,
            StartsAtUtc = period is null ? (DateTime?)null : DateTime.SpecifyKind(period.StartsAtUtc, DateTimeKind.Utc),
            ExpiresAtUtc = period is null ? (DateTime?)null : DateTime.SpecifyKind(period.ExpiresAtUtc, DateTimeKind.Utc),
            Request = request
        });
    }

    [HttpPost("request")]
    public async Task<IActionResult> RequestPremium()
    {
        if (UserId is not int userId) return Unauthorized();
        using var connection = connections.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        var eligible = await connection.ExecuteScalarAsync<bool>("""
            SELECT CAST(CASE WHEN EXISTS (
                SELECT 1 FROM dbo.Users u JOIN dbo.Profiles p ON p.UserId = u.Id
                WHERE u.Id = @UserId AND u.IsActive = 1 AND u.Role = N'user'
                  AND p.AccountType = N'individual'
            ) THEN 1 ELSE 0 END AS bit)
            """, new { UserId = userId }, transaction);
        if (!eligible) return Forbid();
        var lockResult = await connection.ExecuteScalarAsync<int>("""
            DECLARE @Result INT;
            EXEC @Result = sys.sp_getapplock @Resource = @Resource,
                @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 10000;
            SELECT @Result
            """, new { Resource = $"user-premium:{userId}" }, transaction);
        if (lockResult < 0) return Conflict(new { Message = "İşlem şu anda tamamlanamıyor. Tekrar deneyin." });
        var active = await connection.ExecuteScalarAsync<bool>("""
            SELECT CAST(CASE WHEN EXISTS (
                SELECT 1 FROM dbo.UserPremiumSubscriptions s
                JOIN dbo.SubscriptionPlans p ON p.Id = s.PlanId
                WHERE s.UserId = @UserId AND p.Code = N'user_premium' AND p.IsActive = 1
                  AND s.Status = N'active' AND s.CancelledAtUtc IS NULL
                  AND s.StartsAtUtc <= SYSUTCDATETIME() AND SYSUTCDATETIME() < s.ExpiresAtUtc
            ) THEN 1 ELSE 0 END AS bit)
            """, new { UserId = userId }, transaction);
        if (active) return Conflict(new { Message = "Premium üyeliğin zaten etkin." });
        var pendingId = await connection.ExecuteScalarAsync<long?>("""
            SELECT Id FROM dbo.UserPremiumRequests
            WHERE UserId = @UserId AND Status = N'pending'
            """, new { UserId = userId }, transaction);
        if (pendingId is not null) return Ok(new { Id = pendingId.Value, Status = "pending" });
        try
        {
            var id = await connection.ExecuteScalarAsync<long>("""
                INSERT dbo.UserPremiumRequests (UserId, Status)
                OUTPUT INSERTED.Id VALUES (@UserId, N'pending')
                """, new { UserId = userId }, transaction);
            transaction.Commit();
            return Ok(new { Id = id, Status = "pending" });
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return Conflict(new { Message = "Bekleyen bir Premium başvurun var." });
        }
    }

    private sealed class PremiumPeriod
    {
        public DateTime StartsAtUtc { get; set; }
        public DateTime ExpiresAtUtc { get; set; }
    }

    private sealed class PremiumRequest
    {
        public long Id { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAtUtc { get; set; }
        public string? AdminNote { get; set; }
    }
}
