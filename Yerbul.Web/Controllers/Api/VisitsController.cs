using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Yerbul.Domain.Interfaces;

namespace Yerbul.Web.Controllers.Api;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class VisitsController : ControllerBase
{
    private readonly IUserBusinessVisitRepository _visitRepository;
    private readonly IBusinessRepository _businessRepository;
    private readonly ILogger<VisitsController> _logger;

    public VisitsController(
        IUserBusinessVisitRepository visitRepository, 
        IBusinessRepository businessRepository,
        ILogger<VisitsController> logger)
    {
        _visitRepository = visitRepository;
        _businessRepository = businessRepository;
        _logger = logger;
    }

    [HttpPost("record")]
    public async Task<IActionResult> RecordVisit([FromBody] RecordVisitRequest request)
    {
        var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value 
                        ?? User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                        ?? User.FindFirst("sub")?.Value;
        if (!int.TryParse(userIdString, out int userId))
        {
            _logger.LogWarning("RecordVisit: Claim for UserId not found or invalid.");
            return Unauthorized(new { message = "Oturum süresi dolmuş veya geçersiz. Lütfen tekrar giriş yapın." });
        }

        if (request == null || request.BusinessId <= 0)
        {
            return BadRequest(new { message = "Geçersiz işletme bilgisi." });
        }

        var business = await _businessRepository.GetByIdAsync(request.BusinessId);
        if (business is null || !business.IsActive || !business.IsApproved)
            return NotFound(new { message = "İşletme bulunamadı." });

        try
        {
            await _visitRepository.RecordVisitAsync(userId, request.BusinessId);
            return Ok(new { message = "Ziyaret kaydedildi." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ziyaret kaydedilirken sunucu hatası oluştu. UserId: {UserId}, BusinessId: {BusinessId}", userId, request?.BusinessId);
            return StatusCode(500, new { message = "Sunucu hatası: Ziyaret kaydedilemedi." });
        }
    }

    [HttpGet("history")]
    public async Task<IActionResult> GetVisitHistory([FromQuery] int limit = 10)
    {
        var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value 
                        ?? User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                        ?? User.FindFirst("sub")?.Value;
        if (!int.TryParse(userIdString, out int userId))
        {
            return Unauthorized(new { message = "Oturum süresi dolmuş veya geçersiz." });
        }

        try
        {
            var history = await _visitRepository.GetRecentVisitsAsync(userId, limit);
            return Ok(history ?? new List<Domain.Entities.UserBusinessVisit>());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ziyaret geçmişi alınırken hata oluştu. UserId: {UserId}", userId);
            return Ok(new List<object>());
        }
    }

    [HttpGet("frequent")]
    public async Task<IActionResult> GetFrequentVisits([FromQuery] int limit = 10)
    {
        var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value 
                        ?? User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                        ?? User.FindFirst("sub")?.Value;
        if (!int.TryParse(userIdString, out int userId))
        {
            return Unauthorized(new { message = "Oturum süresi dolmuş veya geçersiz." });
        }

        try
        {
            var frequent = await _visitRepository.GetFrequentVisitsAsync(userId, limit);
            
            // Fetch full business details for the frequent visits
            var resultList = new List<object>();
            if (frequent != null)
            {
                foreach (var f in frequent)
                {
                    int businessId = f.BusinessId;
                    var b = await _businessRepository.GetByIdAsync(businessId);
                    if (b != null)
                    {
                        resultList.Add(new {
                            Business = b,
                            VisitCount = f.VisitCount,
                            LastVisit = f.LastVisit
                        });
                    }
                }
            }
            
            return Ok(resultList);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "GetFrequentVisits: Error fetching frequent visits for UserId: {UserId}", userId);
            // Fallback gracefully so frontend map/layout is never disrupted
            return Ok(new List<object>());
        }
    }
}

public class RecordVisitRequest
{
    public int BusinessId { get; set; }
}
