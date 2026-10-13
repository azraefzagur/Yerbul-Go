using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace Yerbul.Web.Controllers.Admin;

[Authorize(Policy = "ActiveAdmin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("Admin/[controller]")]
public class PopupAdsController : Controller {
    
    [HttpGet]
    public IActionResult Index() {
        // Aktif ve pasif tüm reklamları listele
        return View();
    }

    [HttpGet("Create")]
    public IActionResult Create() => NotFound();

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public IActionResult Create(string title, string linkUrl, string targetPages) =>
        StatusCode(StatusCodes.Status501NotImplemented, new { Message = "Popup reklam oluşturma bu sürümde kullanılamıyor." });
}
