using Microsoft.AspNetCore.Mvc;
using Yerbul.Domain.Interfaces;

namespace Yerbul.Web.Controllers.Admin;

[Route("Admin/[controller]")]
public class BusinessesController : Controller {
    
    private readonly IBusinessRepository _businessRepository;

    public BusinessesController(IBusinessRepository businessRepository) {
        _businessRepository = businessRepository;
    }

    [HttpGet]
    public async Task<IActionResult> Index() {
        // Normalde sadece "Bekleyen" işletmeler getirilir
        // Mock veri dönüyoruz, altyapı tamam
        ViewBag.PendingCount = 5;
        return View();
    }

    [HttpPost("Approve/{id}")]
    public async Task<IActionResult> Approve(int id) {
        // var business = await _businessRepository.GetByIdAsync(id);
        // business.IsApproved = true;
        // await _businessRepository.UpdateAsync(business);
        
        TempData["SuccessMessage"] = "İşletme başarıyla onaylandı.";
        return RedirectToAction("Index");
    }

    [HttpPost("Reject/{id}")]
    public async Task<IActionResult> Reject(int id, string reason) {
        // var business = await _businessRepository.GetByIdAsync(id);
        // business.IsApproved = false;
        // business.RejectionReason = reason;
        // await _businessRepository.UpdateAsync(business);
        
        TempData["SuccessMessage"] = "İşletme reddedildi.";
        return RedirectToAction("Index");
    }
}
