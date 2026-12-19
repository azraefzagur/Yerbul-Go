using System.Security.Claims;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Yerbul.Infrastructure.Data;
using Yerbul.Web.Services.Email;

namespace Yerbul.Web.Controllers.Admin;

public sealed class UserPremiumAdminPage
{
    public IEnumerable<UserPremiumAdminRequest> Requests { get; init; } = [];
    public IEnumerable<UserPremiumAdminSubscription> ActiveSubscriptions { get; init; } = [];
}

public sealed class UserPremiumAdminRequest
{
    public long Id { get; set; }
    public int UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public string? AdminNote { get; set; }
}

public sealed class UserPremiumAdminSubscription
{
    public long Id { get; set; }
    public int UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
}

[Authorize(Policy = "ActiveAdmin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("admin/user-premium")]
public sealed class UserPremiumController(IDbConnectionFactory connections,
    ILogger<UserPremiumController> logger, TransactionalEmailNotifier emailNotifier) : Controller
{
    private int? AdminId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ??
        User.FindFirstValue("sub"), out var id) ? id : null;

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        using var connection = connections.CreateConnection();
        var requests = await connection.QueryAsync<UserPremiumAdminRequest>("""
            SELECT TOP (100) r.Id, r.UserId, u.Email, p.FullName, r.Status,
                r.CreatedAtUtc, r.AdminNote
            FROM dbo.UserPremiumRequests r JOIN dbo.Users u ON u.Id = r.UserId
            LEFT JOIN dbo.Profiles p ON p.UserId = u.Id
            ORDER BY CASE WHEN r.Status = N'pending' THEN 0 ELSE 1 END,
                r.CreatedAtUtc DESC, r.Id DESC
            """);
        var active = await connection.QueryAsync<UserPremiumAdminSubscription>("""
            SELECT s.Id, s.UserId, u.Email, p.FullName, s.ExpiresAtUtc
            FROM dbo.UserPremiumSubscriptions s
            JOIN dbo.SubscriptionPlans sp ON sp.Id = s.PlanId
            JOIN dbo.Users u ON u.Id = s.UserId
            LEFT JOIN dbo.Profiles p ON p.UserId = u.Id
            WHERE s.Status = N'active' AND s.CancelledAtUtc IS NULL
              AND s.StartsAtUtc <= SYSUTCDATETIME() AND SYSUTCDATETIME() < s.ExpiresAtUtc
              AND sp.Code = N'user_premium' AND sp.IsActive = 1
            ORDER BY s.ExpiresAtUtc, s.Id
            """);
        return View("~/Views/AdminUserPremium/Index.cshtml", new UserPremiumAdminPage {
            Requests = requests, ActiveSubscriptions = active
        });
    }

    [HttpPost("{id:long}/approve")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Approve(long id) => Decide(id, true, null);

    [HttpPost("{id:long}/reject")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Reject(long id, [FromForm] string? reason) => Decide(id, false, reason);

    private async Task<IActionResult> Decide(long id, bool approve, string? reason)
    {
        if (AdminId is not int adminId) return Forbid();
        if (!approve && (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 500)) {
            TempData["ErrorMessage"] = "Ret gerekçesi 1–500 karakter olmalı.";
            return RedirectToAction(nameof(Index));
        }
        using var connection = connections.CreateConnection();
        connection.Open();
        try
        {
            using var transaction = connection.BeginTransaction();
            var requestUserId = await connection.ExecuteScalarAsync<int?>(
                "SELECT UserId FROM dbo.UserPremiumRequests WHERE Id = @Id",
                new { Id = id }, transaction);
            if (requestUserId is null) return NotFound();
            if (await LockUserAsync(connection, transaction, requestUserId.Value) < 0)
                throw new InvalidOperationException("Premium işlem kilidi alınamadı.");
            var request = await connection.QuerySingleOrDefaultAsync<DecisionRow>("""
                SELECT r.Id, r.UserId, r.Status, u.IsActive,
                    u.Role, p.AccountType
                FROM dbo.UserPremiumRequests r WITH (UPDLOCK, HOLDLOCK)
                JOIN dbo.Users u ON u.Id = r.UserId
                JOIN dbo.Profiles p ON p.UserId = u.Id
                WHERE r.Id = @Id
                """, new { Id = id }, transaction);
            if (request is null || request.Status != "pending") {
                TempData["ErrorMessage"] = "Başvuru artık beklemede değil.";
                return RedirectToAction(nameof(Index));
            }
            if (approve)
            {
                if (!request.IsActive || request.Role != "user" || request.AccountType != "individual") {
                    TempData["ErrorMessage"] = "Etkin bireysel kullanıcı hesabı gerekli.";
                    return RedirectToAction(nameof(Index));
                }
                var active = await connection.ExecuteScalarAsync<bool>("""
                    SELECT CAST(CASE WHEN EXISTS (
                        SELECT 1 FROM dbo.UserPremiumSubscriptions s
                        JOIN dbo.SubscriptionPlans p ON p.Id = s.PlanId
                        WHERE s.UserId = @UserId AND p.Code = N'user_premium'
                          AND p.IsActive = 1 AND s.Status = N'active'
                          AND s.CancelledAtUtc IS NULL
                          AND s.StartsAtUtc <= SYSUTCDATETIME()
                          AND SYSUTCDATETIME() < s.ExpiresAtUtc
                    ) THEN 1 ELSE 0 END AS bit)
                    """, new { request.UserId }, transaction);
                if (active) {
                    TempData["ErrorMessage"] = "Bu kullanıcının Premium üyeliği zaten etkin.";
                    return RedirectToAction(nameof(Index));
                }
                var planId = await connection.ExecuteScalarAsync<int?>("""
                    SELECT Id FROM dbo.SubscriptionPlans
                    WHERE Code = N'user_premium' AND IsActive = 1
                    """, transaction: transaction);
                if (planId is null) throw new InvalidOperationException("Premium planı bulunamadı.");
                await connection.ExecuteAsync("""
                    DECLARE @Now DATETIME2(7) = SYSUTCDATETIME();
                    INSERT dbo.UserPremiumSubscriptions
                        (UserId, PlanId, Status, StartsAtUtc, ExpiresAtUtc, GrantedByUserId)
                    VALUES (@UserId, @PlanId, N'active', @Now, DATEADD(DAY, 30, @Now), @AdminId)
                    """, new { request.UserId, PlanId = planId.Value, AdminId = adminId }, transaction);
            }
            await connection.ExecuteAsync("""
                UPDATE dbo.UserPremiumRequests
                SET Status = @Status, AdminNote = @Reason,
                    ReviewedByUserId = @AdminId, ReviewedAtUtc = SYSUTCDATETIME()
                WHERE Id = @Id AND Status = N'pending'
                """, new { Id = id, AdminId = adminId,
                    Status = approve ? "approved" : "rejected",
                    Reason = approve ? "30 günlük Premium etkinleştirildi." : reason!.Trim() }, transaction);
            transaction.Commit();
            TempData["SuccessMessage"] = approve ? "Premium üyeliği 30 gün için etkinleştirildi." : "Başvuru reddedildi.";
            // Execution Phase 3: queue the activation email after the commit (never throws).
            if (approve) await emailNotifier.NotifyPremiumActivatedAsync(id, request.UserId);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "User Premium request {RequestId} could not be decided", id);
            TempData["ErrorMessage"] = "İşlem tamamlanamadı. Tekrar deneyin.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("subscriptions/{id:long}/revoke")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revoke(long id)
    {
        if (AdminId is not int adminId) return Forbid();
        using var connection = connections.CreateConnection();
        connection.Open();
        try
        {
            using var transaction = connection.BeginTransaction();
            var userId = await connection.ExecuteScalarAsync<int?>("""
                SELECT UserId FROM dbo.UserPremiumSubscriptions WHERE Id = @Id
                """, new { Id = id }, transaction);
            if (userId is null) return NotFound();
            if (await LockUserAsync(connection, transaction, userId.Value) < 0)
                throw new InvalidOperationException("Premium işlem kilidi alınamadı.");
            var changed = await connection.ExecuteAsync("""
                UPDATE dbo.UserPremiumSubscriptions
                SET Status = N'cancelled', CancelledAtUtc = SYSUTCDATETIME(),
                    CancelledByUserId = @AdminId
                WHERE Id = @Id AND Status = N'active' AND CancelledAtUtc IS NULL
                """, new { Id = id, AdminId = adminId }, transaction);
            transaction.Commit();
            TempData[changed == 1 ? "SuccessMessage" : "ErrorMessage"] = changed == 1
                ? "Premium üyeliği iptal edildi." : "Üyelik artık etkin değil.";
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "User Premium subscription {SubscriptionId} could not be revoked", id);
            TempData["ErrorMessage"] = "İptal işlemi tamamlanamadı. Tekrar deneyin.";
        }
        return RedirectToAction(nameof(Index));
    }

    private static Task<int> LockUserAsync(System.Data.IDbConnection connection,
        System.Data.IDbTransaction transaction, int userId) => connection.ExecuteScalarAsync<int>("""
            DECLARE @Result INT;
            EXEC @Result = sys.sp_getapplock @Resource = @Resource,
                @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 10000;
            SELECT @Result
            """, new { Resource = $"user-premium:{userId}" }, transaction);

    private sealed class DecisionRow
    {
        public long Id { get; set; }
        public int UserId { get; set; }
        public string Status { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public string Role { get; set; } = string.Empty;
        public string AccountType { get; set; } = string.Empty;
    }
}
