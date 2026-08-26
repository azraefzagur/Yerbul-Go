using Microsoft.AspNetCore.Mvc;
using Yerbul.Infrastructure.Data;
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

    public CampaignsController(IDbConnectionFactory dbConnectionFactory)
    {
        _dbConnectionFactory = dbConnectionFactory;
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
}
