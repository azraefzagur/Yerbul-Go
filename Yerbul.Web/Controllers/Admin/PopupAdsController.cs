using Microsoft.AspNetCore.Mvc;

namespace Yerbul.Web.Controllers.Admin;

[Route("Admin/[controller]")]
public class PopupAdsController : Controller {
    
    [HttpGet]
    public IActionResult Index() {
        // Aktif ve pasif tüm reklamları listele
        return View();
    }

    [HttpGet("Create")]
    public IActionResult Create() {
        return View();
    }

    [HttpPost("Create")]
    public IActionResult Create(string title, string linkUrl, string targetPages) {
        // Yeni popup reklam DB'ye eklenir
        TempData["SuccessMessage"] = "Yeni reklam başarıyla eklendi.";
        return RedirectToAction("Index");
    }
}
