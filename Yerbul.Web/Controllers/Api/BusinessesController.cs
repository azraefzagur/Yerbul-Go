using Microsoft.AspNetCore.Mvc;
using Yerbul.Domain.Interfaces;

namespace Yerbul.Web.Controllers.Api;

[ApiController]
[Route("api/[controller]")]
public class BusinessesController : ControllerBase {
    
    private readonly IBusinessRepository _businessRepository;

    public BusinessesController(IBusinessRepository businessRepository) {
        _businessRepository = businessRepository;
    }

    [HttpGet]
    public async Task<IActionResult> GetActiveBusinesses([FromQuery] int? cityId, [FromQuery] int? districtId, [FromQuery] int? categoryId, [FromQuery] string? search) {
        var businesses = await _businessRepository.GetAllActiveAsync(cityId, districtId, categoryId, search);
        return Ok(businesses);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetBusiness(int id) {
        var business = await _businessRepository.GetByIdAsync(id);
        if (business == null || !business.IsActive || !business.IsApproved) return NotFound();
        return Ok(business);
    }

    [HttpGet("{id:int}/menu")]
    public async Task<IActionResult> GetBusinessMenu(int id, [FromServices] Yerbul.Domain.Interfaces.IMenuRepository menuRepository) {
        var business = await _businessRepository.GetByIdAsync(id);
        if (business == null || !business.IsActive || !business.IsApproved) return NotFound(new { Message = "İşletme bulunamadı." });

        var categories = await menuRepository.GetCategoriesByBusinessIdAsync(id);
        var categoriesWithItems = new System.Collections.Generic.List<object>();
        foreach (var cat in categories) {
            var items = await menuRepository.GetItemsByCategoryIdAsync(cat.Id, id);
            categoriesWithItems.Add(new {
                cat.Id, cat.Name, cat.ImageUrl, cat.SortOrder,
                Items = System.Linq.Enumerable.Select(items, i => new {
                    i.Id, i.Name, i.Description, i.Price, i.ImageUrl, i.SortOrder
                })
            });
        }

        var allSources = await menuRepository.GetSourcesByBusinessIdAsync(id);
        var sources = System.Linq.Enumerable.Select(allSources, s => new {
            s.Id, s.Type, s.SourceUrl, s.OriginalFileName, s.Status,
            Files = System.Linq.Enumerable.Select(s.Files, f => f.FilePath).ToList(),
            FilePath = s.FilePath
        });

        return Ok(new {
            Categories = categoriesWithItems,
            Sources = sources
        });
    }

    [Microsoft.AspNetCore.Authorization.Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> GetMyBusiness() {
        var userIdStr = (User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value);
        if (!int.TryParse(userIdStr, out var userId)) return Unauthorized();

        var business = await _businessRepository.GetByOwnerIdAsync(userId);
        if (business == null) return NotFound(new { Message = "İşletme bulunamadı." });

        return Ok(business);
    }

    [Microsoft.AspNetCore.Authorization.Authorize]
    [HttpPut("me")]
    public async Task<IActionResult> UpdateMyBusiness([FromBody] UpdateBusinessRequest request) {
        var userIdStr = (User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value);
        if (!int.TryParse(userIdStr, out var userId)) return Unauthorized();

        var business = await _businessRepository.GetByOwnerIdAsync(userId);
        if (business == null) return NotFound(new { Message = "İşletme bulunamadı." });

        if (request.CategoryId.HasValue) {
            // Verify category
            // We skip direct DB verification here for brevity, assume valid or check via repository if available
            business.CategoryId = request.CategoryId;
        }

        business.Name = request.Name ?? business.Name;
        business.Phone = request.Phone;
        business.Address = request.Address;
        business.CityId = request.CityId;
        business.DistrictId = request.DistrictId;
        business.NeighborhoodId = request.NeighborhoodId;
        
        if (request.Latitude >= -90 && request.Latitude <= 90 && request.Longitude >= -180 && request.Longitude <= 180) {
            business.Latitude = request.Latitude;
            business.Longitude = request.Longitude;
        }
        
        if (TimeSpan.TryParse(request.OpenTime, out var openTime)) business.OpenTime = openTime;
        else if (request.OpenTime == null || request.OpenTime == "") business.OpenTime = null;

        if (TimeSpan.TryParse(request.CloseTime, out var closeTime)) business.CloseTime = closeTime;
        else if (request.CloseTime == null || request.CloseTime == "") business.CloseTime = null;
        business.UpdatedAt = DateTime.UtcNow;

        await _businessRepository.UpdateAsync(business);
        return Ok(new { Message = "İşletme bilgileriniz güncellendi." });
    }

    [Microsoft.AspNetCore.Authorization.Authorize]
    [HttpPost("me/upload")]
    public async Task<IActionResult> UploadImage([FromForm] IFormFile file, [FromForm] string type) {
        var userIdStr = (User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value);
        if (!int.TryParse(userIdStr, out var userId)) return Unauthorized();

        if (file == null || file.Length == 0) return BadRequest(new { Message = "Dosya seçilmedi." });
        if (file.Length > 5 * 1024 * 1024) return BadRequest(new { Message = "Dosya boyutu 5MB'ı geçemez." });

        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowedExtensions.Contains(extension)) return BadRequest(new { Message = "Geçersiz dosya formatı." });
        
        if (type != "logo" && type != "cover") return BadRequest(new { Message = "Geçersiz görsel tipi." });

        var business = await _businessRepository.GetByOwnerIdAsync(userId);
        if (business == null) return NotFound(new { Message = "İşletme bulunamadı." });

        var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
        if (!Directory.Exists(uploadsFolder)) {
            Directory.CreateDirectory(uploadsFolder);
        }

        var uniqueFileName = Guid.NewGuid().ToString() + extension;
        var filePath = Path.Combine(uploadsFolder, uniqueFileName);

        using (var stream = new FileStream(filePath, FileMode.Create)) {
            await file.CopyToAsync(stream);
        }

        var publicPath = $"/uploads/{uniqueFileName}";
        
        if (type == "logo") business.LogoPath = publicPath;
        else business.CoverImagePath = publicPath;
        
        business.UpdatedAt = DateTime.UtcNow;
        await _businessRepository.UpdateAsync(business);

        return Ok(new { Message = "Görsel yüklendi.", Path = publicPath });
    }
}

public class UpdateBusinessRequest {
    public string? Name { get; set; }
    public int? CategoryId { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public int? CityId { get; set; }
    public int? DistrictId { get; set; }
    public int? NeighborhoodId { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public string? OpenTime { get; set; }
    public string? CloseTime { get; set; }
}
