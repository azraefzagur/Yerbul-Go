using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Yerbul.Infrastructure.Data;
using Yerbul.Domain.Interfaces;
using Yerbul.Domain.Entities;
using Dapper;

namespace Yerbul.Web.Controllers.Api;

public class CampaignDto
{
    public int Id { get; set; }
    public int BusinessId { get; set; }
    public string BusinessName { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
    public string DiscountLabel { get; set; }
    public string Conditions { get; set; }
    public string Category { get; set; }
    public string Distance { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string ImageUrl { get; set; }
    public string Status { get; set; }
    public string Address { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
}

[ApiController]
[Route("api/[controller]")]
public class CampaignsController : ControllerBase
{
    private readonly IDbConnectionFactory _dbConnectionFactory;
    private readonly ICampaignRepository _campaignRepository;
    private readonly IBusinessRepository _businessRepository;
    private readonly IWebHostEnvironment _env;

    public CampaignsController(IDbConnectionFactory dbConnectionFactory, ICampaignRepository campaignRepository, IBusinessRepository businessRepository, IWebHostEnvironment env)
    {
        _dbConnectionFactory = dbConnectionFactory;
        _campaignRepository = campaignRepository;
        _businessRepository = businessRepository;
        _env = env;
    }

    private async Task<int?> GetUserBusinessIdAsync()
    {
        var userIdStr = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value 
                        ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value;
        if (!int.TryParse(userIdStr, out var userId)) return null;

        var business = await _businessRepository.GetByOwnerIdAsync(userId);
        return business?.Id;
    }

    [HttpGet]
    public async Task<IActionResult> GetCampaigns([FromQuery] string? category = null)
    {
        using var connection = _dbConnectionFactory.CreateConnection();
        
        var sql = @"
            SELECT 
                c.Id, 
                b.Id AS BusinessId,
                b.Name AS BusinessName, 
                c.Title, 
                c.Description, 
                c.Conditions AS DiscountLabel, 
                c.Conditions,
                cat.Name AS Category, 
                '0.5 km' AS Distance, 
                c.StartDate,
                c.EndDate,
                COALESCE(b.Address, 'İstanbul, Türkiye') AS Address,
                b.Latitude,
                b.Longitude,
                CASE 
                    WHEN cat.Name = 'Market' THEN 'https://images.unsplash.com/photo-1604719312566-8912e9227c6a?auto=format&fit=crop&w=500&q=80'
                    WHEN cat.Name = 'Restoran' THEN 'https://images.unsplash.com/photo-1555396273-367ea4eb4db5?auto=format&fit=crop&w=500&q=80'
                    WHEN cat.Name = 'Kafe' THEN 'https://images.unsplash.com/photo-1501339847302-ac426a4a7cbb?auto=format&fit=crop&w=500&q=80'
                    WHEN cat.Name = 'Eczane' THEN 'https://images.unsplash.com/photo-1587854692152-cbe660dbde88?auto=format&fit=crop&w=500&q=80'
                    ELSE 'https://images.unsplash.com/photo-1555396273-367ea4eb4db5?auto=format&fit=crop&w=500&q=80'
                END AS ImageUrl,
                c.Status
            FROM Campaigns c
            JOIN Businesses b ON c.BusinessId = b.Id
            LEFT JOIN Categories cat ON b.CategoryId = cat.Id
            WHERE c.Status = 'published' AND CAST(c.EndDate AS DATE) >= CAST(GETDATE() AS DATE)";

        if (!string.IsNullOrEmpty(category) && category != "Tümü")
        {
            sql += " AND cat.Name = @Category";
        }

        var campaigns = await connection.QueryAsync<CampaignDto>(sql, new { Category = category });
        
        return Ok(campaigns);
    }

    [Authorize]
    [HttpGet("my")]
    public async Task<IActionResult> GetMyCampaigns()
    {
        var businessId = await GetUserBusinessIdAsync();
        if (businessId == null) return Unauthorized(new { Message = "İşletme bulunamadı." });

        var campaigns = await _campaignRepository.GetByBusinessIdAsync(businessId.Value);

        var today = DateTime.UtcNow.Date;
        var result = campaigns.Select(c => {
            string status = "Active";
            if (!c.IsActive) status = "Passive";
            else if (c.StartDate.Date > today) status = "Upcoming";
            else if (c.EndDate.Date < today) status = "Finished";

            return new {
                c.Id, c.BusinessId, c.Title, c.Description, status, 
                c.CampaignType, c.BadgeText, c.ImageUrl, c.StartDate, c.EndDate,
                c.ViewCount, c.UsageCount, c.DiscountRate, c.IsActive
            };
        });

        return Ok(result);
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> CreateCampaign([FromForm] Campaign campaign, IFormFile? image)
    {
        var businessId = await GetUserBusinessIdAsync();
        if (businessId == null) return Unauthorized(new { Message = "İşletme bulunamadı." });

        if (string.IsNullOrWhiteSpace(campaign.Title)) return BadRequest(new { Message = "Kampanya adı zorunludur." });
        if (campaign.StartDate > campaign.EndDate) return BadRequest(new { Message = "Başlangıç tarihi bitiş tarihinden büyük olamaz." });

        campaign.BusinessId = businessId.Value;
        campaign.CreatedAt = DateTime.UtcNow;
        campaign.UpdatedAt = DateTime.UtcNow;

        if (image != null && image.Length > 0)
        {
            var ext = Path.GetExtension(image.FileName).ToLowerInvariant();
            if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".webp") return BadRequest(new { Message = "Geçersiz görsel formatı." });

            var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "campaigns");
            Directory.CreateDirectory(uploadsFolder);
            var fileName = Guid.NewGuid().ToString() + ext;
            var filePath = Path.Combine(uploadsFolder, fileName);
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await image.CopyToAsync(stream);
            }
            campaign.ImageUrl = "/uploads/campaigns/" + fileName;
        }

        await _campaignRepository.AddAsync(campaign);
        return Ok(new { Message = "Kampanya oluşturuldu." });
    }

    [Authorize]
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateCampaign(int id, [FromForm] Campaign updateDto, IFormFile? image)
    {
        var businessId = await GetUserBusinessIdAsync();
        if (businessId == null) return Unauthorized(new { Message = "İşletme bulunamadı." });

        var existing = await _campaignRepository.GetByIdAsync(id);
        if (existing == null || existing.BusinessId != businessId.Value) return NotFound();

        if (string.IsNullOrWhiteSpace(updateDto.Title)) return BadRequest(new { Message = "Kampanya adı zorunludur." });
        if (updateDto.StartDate > updateDto.EndDate) return BadRequest(new { Message = "Başlangıç tarihi bitiş tarihinden büyük olamaz." });

        existing.Title = updateDto.Title;
        existing.Description = updateDto.Description;
        existing.StartDate = updateDto.StartDate;
        existing.EndDate = updateDto.EndDate;
        existing.CampaignType = updateDto.CampaignType;
        existing.BadgeText = updateDto.BadgeText;
        existing.DiscountRate = updateDto.DiscountRate;
        existing.IsActive = updateDto.IsActive;
        existing.UpdatedAt = DateTime.UtcNow;

        if (image != null && image.Length > 0)
        {
            var ext = Path.GetExtension(image.FileName).ToLowerInvariant();
            if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".webp") return BadRequest(new { Message = "Geçersiz görsel formatı." });

            var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "campaigns");
            Directory.CreateDirectory(uploadsFolder);
            var fileName = Guid.NewGuid().ToString() + ext;
            var filePath = Path.Combine(uploadsFolder, fileName);
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await image.CopyToAsync(stream);
            }
            existing.ImageUrl = "/uploads/campaigns/" + fileName;
        }

        await _campaignRepository.UpdateAsync(existing);
        return Ok(new { Message = "Kampanya güncellendi." });
    }

    [Authorize]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteCampaign(int id)
    {
        var businessId = await GetUserBusinessIdAsync();
        if (businessId == null) return Unauthorized(new { Message = "İşletme bulunamadı." });

        var existing = await _campaignRepository.GetByIdAsync(id);
        if (existing == null || existing.BusinessId != businessId.Value) return NotFound();

        await _campaignRepository.DeleteAsync(id);
        return Ok(new { Message = "Kampanya silindi." });
    }
}
