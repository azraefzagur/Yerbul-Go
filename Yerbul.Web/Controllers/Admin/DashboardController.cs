using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Yerbul.Domain.Interfaces;

namespace Yerbul.Web.Controllers.Admin;

[Authorize(Policy = "ActiveAdmin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("admin")]
public sealed class DashboardController : Controller {
    private readonly IAdminBusinessRepository _applications;
    public DashboardController(IAdminBusinessRepository applications) => _applications = applications;

    [HttpGet("")]
    [HttpGet("dashboard")]
    public async Task<IActionResult> Index() =>
        View("~/Views/AdminDashboard/Index.cshtml", await _applications.GetCountsAsync());
}
