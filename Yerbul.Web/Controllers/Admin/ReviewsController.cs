using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Yerbul.Application.Services;
using Yerbul.Domain.Interfaces;

namespace Yerbul.Web.Controllers.Admin;

[Authorize(Policy = "ActiveAdmin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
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
    [ValidateAntiForgeryToken]
    public IActionResult Approve(int id) => StatusCode(StatusCodes.Status501NotImplemented, new { Message = "Yorum onayı bu sürümde kullanılamıyor." });

    [HttpPost("Reject/{id}")]
    [ValidateAntiForgeryToken]
    public IActionResult Reject(int id) => StatusCode(StatusCodes.Status501NotImplemented, new { Message = "Yorum reddi bu sürümde kullanılamıyor." });
}
