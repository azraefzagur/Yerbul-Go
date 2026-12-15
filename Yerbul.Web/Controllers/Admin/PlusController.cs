using System.Security.Claims;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Yerbul.Infrastructure.Data;

namespace Yerbul.Web.Controllers.Admin;

public sealed class PlusAdminRequest
{
    public long Id { get; set; }
    public int BusinessId { get; set; }
    public string BusinessName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public string? AdminNote { get; set; }
}

[Authorize(Policy = "ActiveAdmin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("admin/plus")]
public sealed class PlusController(IDbConnectionFactory connections, ILogger<PlusController> logger) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        using var connection = connections.CreateConnection();
        var requests = await connection.QueryAsync<PlusAdminRequest>(@"
            SELECT TOP (100) r.Id, r.BusinessId, b.Name AS BusinessName, r.Status,
                   r.CreatedAtUtc, r.ReviewedAtUtc, r.AdminNote
            FROM dbo.BusinessPlusRequests r JOIN dbo.Businesses b ON b.Id = r.BusinessId
            ORDER BY CASE WHEN r.Status = N'pending' THEN 0 ELSE 1 END,
                     r.CreatedAtUtc DESC, r.Id DESC");
        return View("~/Views/AdminPlus/Index.cshtml", requests);
    }

    [HttpPost("{id:long}/approve")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Approve(long id) => Decide(id, true, null);

    [HttpPost("{id:long}/reject")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Reject(long id, [FromForm] string? reason) => Decide(id, false, reason);

    private async Task<IActionResult> Decide(long id, bool approve, string? reason)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var adminId))
            return Forbid();
        if (!approve && (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 500))
        {
            TempData["ErrorMessage"] = "Ret gerekçesi 1–500 karakter olmalı.";
            return RedirectToAction(nameof(Index));
        }
        using var connection = connections.CreateConnection();
        connection.Open();
        try
        {
            using var transaction = connection.BeginTransaction();
            var request = await connection.QuerySingleOrDefaultAsync<PlusDecisionRow>(@"
                SELECT r.Id, r.BusinessId, r.Status, b.IsActive, b.IsApproved
                FROM dbo.BusinessPlusRequests r WITH (UPDLOCK, HOLDLOCK)
                JOIN dbo.Businesses b ON b.Id = r.BusinessId WHERE r.Id = @Id",
                new { Id = id }, transaction);
            if (request is null || request.Status != "pending")
            {
                TempData["ErrorMessage"] = "Başvuru artık beklemede değil.";
                return RedirectToAction(nameof(Index));
            }
            if (approve)
            {
                if (!request.IsActive || !request.IsApproved)
                {
                    TempData["ErrorMessage"] = "İşletme yayında ve onaylı olmalı.";
                    return RedirectToAction(nameof(Index));
                }
                var lockResult = await connection.ExecuteScalarAsync<int>(@"
                    DECLARE @Result INT;
                    EXEC @Result = sys.sp_getapplock @Resource = @Resource,
                         @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 10000;
                    SELECT @Result", new { Resource = $"plus-subscription-business:{request.BusinessId}" }, transaction);
                if (lockResult < 0) throw new InvalidOperationException("Premium işlem kilidi alınamadı.");
                var active = await connection.ExecuteScalarAsync<bool>(@"
                    SELECT CAST(CASE WHEN EXISTS (
                        SELECT 1 FROM dbo.BusinessSubscriptions s JOIN dbo.SubscriptionPlans p ON p.Id = s.PlanId
                        WHERE s.BusinessId = @BusinessId AND p.Code = N'plus'
                          AND s.Status IN (N'active', N'scheduled') AND s.CancelledAtUtc IS NULL
                          AND s.StartsAtUtc <= SYSUTCDATETIME() AND SYSUTCDATETIME() < s.ExpiresAtUtc
                    ) THEN 1 ELSE 0 END AS bit)", new { request.BusinessId }, transaction);
                if (active)
                {
                    TempData["ErrorMessage"] = "Bu işletmenin Premium üyeliği zaten etkin.";
                    return RedirectToAction(nameof(Index));
                }
                var planId = await connection.ExecuteScalarAsync<int?>(
                    "SELECT Id FROM dbo.SubscriptionPlans WHERE Code = N'plus' AND IsActive = 1", transaction: transaction);
                if (planId is null) throw new InvalidOperationException("Premium planı bulunamadı.");
                await connection.ExecuteAsync(@"
                    EXEC sys.sp_set_session_context @key=N'SubscriptionActorUserId', @value=@AdminId;
                    EXEC sys.sp_set_session_context @key=N'SubscriptionChangeReason', @value=N'Yönetici onaylı 30 günlük Premium';",
                    new { AdminId = adminId }, transaction);
                await connection.ExecuteAsync(@"
                    DECLARE @Now DATETIME2(7) = SYSUTCDATETIME();
                    INSERT dbo.BusinessSubscriptions
                        (BusinessId, PlanId, Status, StartsAtUtc, ExpiresAtUtc)
                    VALUES (@BusinessId, @PlanId, N'active', @Now, DATEADD(DAY, 30, @Now));",
                    new { request.BusinessId, PlanId = planId.Value }, transaction);
            }
            await connection.ExecuteAsync(@"
                UPDATE dbo.BusinessPlusRequests
                SET Status = @Status, AdminNote = @Reason, ReviewedByUserId = @AdminId,
                    ReviewedAtUtc = SYSUTCDATETIME()
                WHERE Id = @Id AND Status = N'pending'",
                new { Id = id, AdminId = adminId, Status = approve ? "approved" : "rejected",
                    Reason = approve ? "30 günlük Premium etkinleştirildi." : reason!.Trim() }, transaction);
            transaction.Commit();
            TempData["SuccessMessage"] = approve ? "Premium üyeliği 30 gün için etkinleştirildi." : "Başvuru reddedildi.";
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Plus request {RequestId} could not be decided", id);
            TempData["ErrorMessage"] = "İşlem tamamlanamadı. Kayıt değişmedi; tekrar deneyin.";
        }
        finally
        {
            if (connection.State == System.Data.ConnectionState.Open)
            {
                try { await connection.ExecuteAsync(@"
                    EXEC sys.sp_set_session_context @key=N'SubscriptionActorUserId', @value=NULL;
                    EXEC sys.sp_set_session_context @key=N'SubscriptionChangeReason', @value=NULL;"); } catch { }
            }
        }
        return RedirectToAction(nameof(Index));
    }

    private sealed class PlusDecisionRow
    {
        public long Id { get; set; }
        public int BusinessId { get; set; }
        public string Status { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public bool IsApproved { get; set; }
    }
}
