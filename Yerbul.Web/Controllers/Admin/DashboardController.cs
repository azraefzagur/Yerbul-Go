using Microsoft.AspNetCore.Mvc;

namespace Yerbul.Web.Controllers.Admin;

// Not: [Authorize(Roles = "admin")] eklenmelidir.
[Route("Admin/[controller]")]
public class DashboardController : Controller {
    
    [HttpGet]
    public IActionResult Index() {
        // İstatistikler (Mock)
        ViewBag.TotalBusinesses = 1250;
        ViewBag.PendingApprovals = 45;
        ViewBag.TranslationQueue = 120;
        ViewBag.AvgAIScore = 8.4;
        
        return View();
        // View("Index", "_AdminLayout") olarak dönecektir.
    }
}
