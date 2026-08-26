using Microsoft.AspNetCore.Mvc;
using Yerbul.Application.Services;
using Yerbul.Domain.Interfaces;

namespace Yerbul.Web.Controllers.Admin;

[Route("Admin/[controller]")]
public class ReviewsController : Controller {
    
    private readonly IReviewRepository _reviewRepository;
    private readonly ReviewAIScoringService _aiScoringService;

    public ReviewsController(IReviewRepository reviewRepository, ReviewAIScoringService aiScoringService) {
        _reviewRepository = reviewRepository;
        _aiScoringService = aiScoringService;
    }

    [HttpGet]
    public async Task<IActionResult> Index() {
        // Mock bekleyen yorumlar listesi
        return View();
    }

    [HttpPost("Approve/{id}")]
    public async Task<IActionResult> Approve(int id, int businessId, string comment) {
        // 1. Yorumu DB'de onaylandı işaretle
        // var review = await _reviewRepository.GetByIdAsync(id);
        // review.IsApproved = true;
        // await _reviewRepository.UpdateAsync(review);
        
        // 2. Yapay Zeka (AI) puanlama sürecini tetikle!
        await _aiScoringService.ProcessApprovedReviewAsync(id, businessId, comment);
        
        TempData["SuccessMessage"] = "Yorum onaylandı ve AI analizine gönderildi.";
        return RedirectToAction("Index");
    }

    [HttpPost("Reject/{id}")]
    public async Task<IActionResult> Reject(int id) {
        // await _reviewRepository.DeleteAsync(id);
        TempData["SuccessMessage"] = "Yorum silindi/reddedildi.";
        return RedirectToAction("Index");
    }
}
