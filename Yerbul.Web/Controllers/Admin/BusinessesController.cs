using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Yerbul.Domain.Interfaces;
using Yerbul.Web.Models;
using Yerbul.Web.Services.Email;

namespace Yerbul.Web.Controllers.Admin;

[Authorize(Policy = "ActiveAdmin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("admin/businesses")]
public sealed class BusinessesController : Controller {
    private readonly IAdminBusinessRepository _applications;
    private readonly TransactionalEmailNotifier _emailNotifier;
    public BusinessesController(IAdminBusinessRepository applications, TransactionalEmailNotifier emailNotifier) {
        _applications = applications;
        _emailNotifier = emailNotifier;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] string status = "pending") {
        if (status is not ("pending" or "approved" or "rejected")) return BadRequest();
        ViewData["Status"] = status;
        ViewData["Counts"] = await _applications.GetCountsAsync();
        var applications = await _applications.GetApplicationsAsync(status);
        return View("~/Views/AdminBusinesses/Index.cshtml", applications);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id) {
        var application = await _applications.GetApplicationAsync(id);
        if (application == null) return NotFound();
        var decisions = await _applications.GetDecisionsAsync(id);
        return View("~/Views/AdminBusinesses/Details.cshtml", new AdminBusinessDetailViewModel(application, decisions));
    }

    [HttpPost("{id:int}/approve")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Approve(int id) => Decide(id, "approved", null);

    [HttpPost("{id:int}/reject")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Reject(int id, [FromForm] string? reason) => Decide(id, "rejected", reason);

    private async Task<IActionResult> Decide(int id, string decision, string? reason) {
        if (decision == "rejected" && (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 1000)) {
            TempData["ErrorMessage"] = "Ret gerekçesi 1–1000 karakter olmalıdır.";
            return RedirectToAction(nameof(Details), new { id });
        }
        var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!int.TryParse(idClaim, out var adminId)) return Forbid();

        try {
            var decided = await _applications.DecideAsync(id, adminId, decision, reason);
            if (!decided) {
                TempData["ErrorMessage"] = "Başvuru beklemede değil veya bulunamadı; işlem yapılmadı.";
                return RedirectToAction(nameof(Details), new { id });
            }
        } catch (UnauthorizedAccessException) {
            return Forbid();
        }

        // Execution Phase 3: decision is committed; queue the owner notification.
        await _emailNotifier.NotifyBusinessDecisionAsync(id, decision, reason);

        TempData["SuccessMessage"] = decision == "approved" ? "İşletme onaylandı." : "İşletme gerekçesiyle reddedildi.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
