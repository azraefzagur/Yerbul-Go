using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using Yerbul.Application.DTOs.Menu;
using Yerbul.Application.Services;
using Yerbul.Domain.Interfaces;
using Yerbul.Domain.Entities;

namespace Yerbul.Web.Controllers.Api;

[ApiController]
[Route("api/menu")]
[Authorize]
public class MenuController : ControllerBase {
    private readonly MenuService _menuService;
    private readonly IBusinessRepository _businessRepository;
    private readonly IMenuRepository _menuRepository;
    public MenuController(MenuService menuService, IBusinessRepository businessRepository, IMenuRepository menuRepository) {
        _menuService = menuService;
        _businessRepository = businessRepository;
        _menuRepository = menuRepository;
    }

    private async Task<int?> GetUserBusinessIdAsync() {
        var userIdStr = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value 
                        ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value
                        ?? User.FindFirst("sub")?.Value
                        ?? User.FindFirst("nameid")?.Value;
        if (!int.TryParse(userIdStr, out var userId)) return null;

        var business = await _businessRepository.GetByOwnerIdAsync(userId);
        return business?.Id;
    }

    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories() {
        var businessId = await GetUserBusinessIdAsync();
        if (businessId == null) return Unauthorized(new { Message = "İşletme bulunamadı." });

        var categories = await _menuService.GetCategoriesAsync(businessId.Value);
        return Ok(categories);
    }

    [HttpPut("categories/order")]
    public async Task<IActionResult> ReorderCategories([FromBody] ReorderMenuCategoriesRequest request) {
        var businessId = await GetUserBusinessIdAsync();
        if (businessId == null) return Unauthorized();
        if (request.CategoryIds == null || request.CategoryIds.Count > 100 ||
            !await _menuRepository.ReorderCategoriesAsync(businessId.Value, request.CategoryIds))
            return BadRequest(new { Message = "Kategori sırası geçersiz. Listeyi yenileyip tekrar deneyin." });
        return Ok(new { Message = "Kategori sırası kaydedildi." });
    }

    [HttpPost("categories")]
    public async Task<IActionResult> CreateCategory([FromForm] CreateMenuCategoryRequest request, [FromForm] IFormFile? image) {
        var businessId = await GetUserBusinessIdAsync();
        if (businessId == null) return Unauthorized(new { Message = "İşletme bulunamadı." });

        if (string.IsNullOrWhiteSpace(request.Name)) return BadRequest(new { Message = "Kategori adı boş olamaz." });

        string? publicPath = null;
        if (image != null && image.Length > 0) {
            publicPath = await SaveFileAsync(image, "categories");
            if (publicPath == null) return BadRequest(new { Message = "Geçersiz dosya yüklemesi." });
        }

        var category = await _menuService.CreateCategoryAsync(businessId.Value, request, publicPath);
        if (category == null) return BadRequest(new { Message = "Kategori oluşturulamadı. Aynı isimde bir kategori olabilir." });

        return Ok(new { Message = "Kategori başarıyla oluşturuldu.", Data = category });
    }

    [HttpPut("categories/{id}")]
    public async Task<IActionResult> UpdateCategory(int id, [FromForm] UpdateMenuCategoryRequest request, [FromForm] IFormFile? image) {
        var businessId = await GetUserBusinessIdAsync();
        if (businessId == null) return Unauthorized(new { Message = "İşletme bulunamadı." });

        if (string.IsNullOrWhiteSpace(request.Name)) return BadRequest(new { Message = "Kategori adı boş olamaz." });

        string? publicPath = null;
        if (image != null && image.Length > 0) {
            publicPath = await SaveFileAsync(image, "categories");
            if (publicPath == null) return BadRequest(new { Message = "Geçersiz dosya yüklemesi." });
        }

        var success = await _menuService.UpdateCategoryAsync(id, businessId.Value, request, publicPath);
        if (!success) return BadRequest(new { Message = "Kategori güncellenemedi veya bulunamadı." });

        return Ok(new { Message = "Kategori güncellendi." });
    }

    [HttpDelete("categories/{id}")]
    public async Task<IActionResult> DeleteCategory(int id) {
        var businessId = await GetUserBusinessIdAsync();
        if (businessId == null) return Unauthorized(new { Message = "İşletme bulunamadı." });

        var (success, message) = await _menuService.DeleteCategoryAsync(id, businessId.Value);
        if (!success) return BadRequest(new { Message = message });

        return Ok(new { Message = message });
    }

    [HttpGet("categories/{categoryId}/items")]
    public async Task<IActionResult> GetItems(int categoryId) {
        var businessId = await GetUserBusinessIdAsync();
        if (businessId == null) return Unauthorized(new { Message = "İşletme bulunamadı." });

        var items = await _menuService.GetItemsAsync(categoryId, businessId.Value);
        return Ok(items);
    }

    [HttpGet("items/recent")]
    public async Task<IActionResult> GetRecentItems() {
        var businessId = await GetUserBusinessIdAsync();
        if (businessId == null) return Unauthorized(new { Message = "İşletme bulunamadı." });

        var items = await _menuService.GetRecentItemsAsync(businessId.Value, 5);
        return Ok(items);
    }

    [HttpPost("items")]
    public async Task<IActionResult> CreateItem([FromForm] CreateMenuItemRequest request, [FromForm] IFormFile? image,
        [FromForm(Name = "price")] string? price) {
        var businessId = await GetUserBusinessIdAsync();
        if (businessId == null) return Unauthorized();

        if (string.IsNullOrWhiteSpace(request.Name)) return BadRequest(new { Message = "Ürün adı boş olamaz." });
        if (!decimal.TryParse(price, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var parsedPrice)
            || parsedPrice <= 0 || decimal.Round(parsedPrice, 2) != parsedPrice)
            return BadRequest(new { Message = "Geçerli bir fiyat girin." });
        request.Price = parsedPrice;

        string? publicPath = null;
        if (image != null && image.Length > 0) {
            publicPath = await SaveFileAsync(image, "items");
            if (publicPath == null) return BadRequest(new { Message = "Geçersiz dosya yüklemesi." });
        }

        var item = await _menuService.CreateItemAsync(businessId.Value, request, publicPath);
        if (item == null) return BadRequest(new { Message = "Ürün eklenemedi. Kategori seçimi hatalı olabilir." });

        return Ok(new { Message = "Ürün başarıyla eklendi.", Data = item });
    }

    [HttpPut("items/{id}")]
    public async Task<IActionResult> UpdateItem(int id, [FromForm] UpdateMenuItemRequest request, [FromForm] IFormFile? image,
        [FromForm(Name = "price")] string? price) {
        var businessId = await GetUserBusinessIdAsync();
        if (businessId == null) return Unauthorized();

        if (string.IsNullOrWhiteSpace(request.Name)) return BadRequest(new { Message = "Ürün adı boş olamaz." });
        if (!decimal.TryParse(price, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var parsedPrice)
            || parsedPrice <= 0 || decimal.Round(parsedPrice, 2) != parsedPrice)
            return BadRequest(new { Message = "Geçerli bir fiyat girin." });
        request.Price = parsedPrice;

        string? publicPath = null;
        if (image != null && image.Length > 0) {
            publicPath = await SaveFileAsync(image, "items");
            if (publicPath == null) return BadRequest(new { Message = "Geçersiz dosya yüklemesi." });
        }

        var success = await _menuService.UpdateItemAsync(id, businessId.Value, request, publicPath);
        if (!success) return BadRequest(new { Message = "Ürün güncellenemedi veya bulunamadı." });

        return Ok(new { Message = "Ürün güncellendi." });
    }

    [HttpDelete("items/{id}")]
    public async Task<IActionResult> DeleteItem(int id) {
        var businessId = await GetUserBusinessIdAsync();
        if (businessId == null) return Unauthorized();

        var success = await _menuService.DeleteItemAsync(id, businessId.Value);
        if (!success) return BadRequest(new { Message = "Ürün bulunamadı." });

        return Ok(new { Message = "Ürün silindi." });
    }

    [HttpGet("sources")]
    public async Task<IActionResult> GetSources() {
        var businessId = await GetUserBusinessIdAsync();
        if (businessId == null) return Unauthorized();

        var sources = await _menuRepository.GetSourcesByBusinessIdAsync(businessId.Value);
        
        var response = sources.Select(s => new {
            id = s.Id,
            type = s.Type,
            status = s.Status,
            displayName = s.OriginalFileName ?? s.SourceUrl ?? (s.Type + " Yüklemesi"),
            url = s.SourceUrl,
            files = !string.IsNullOrEmpty(s.FilePath) ? new[] {
                new {
                    fileName = s.OriginalFileName,
                    fileUrl = s.FilePath
                }
            } : Array.Empty<object>(),
            createdAt = s.CreatedAt
        });

        return Ok(response);
    }

    [HttpDelete("sources/{id}")]
    public async Task<IActionResult> DeleteSource(int id) {
        var businessId = await GetUserBusinessIdAsync();
        if (businessId == null) return Unauthorized();

        var source = await _menuRepository.GetSourceByIdAsync(id, businessId.Value);
        if (source == null) return NotFound();

        // Optionally, delete physical files here if they exist
        foreach(var f in source.Files) {
            var fullPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", f.FilePath.TrimStart('/'));
            if (System.IO.File.Exists(fullPath)) System.IO.File.Delete(fullPath);
        }
        if (!string.IsNullOrEmpty(source.FilePath)) {
            var fullPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", source.FilePath.TrimStart('/'));
            if (System.IO.File.Exists(fullPath)) System.IO.File.Delete(fullPath);
        }

        await _menuRepository.DeleteSourceAsync(id, businessId.Value);
        return Ok(new { Message = "Kaynak başarıyla silindi." });
    }

    [HttpGet("sources/{id}")]
    public async Task<IActionResult> GetSourceDetails(int id) {
        var businessId = await GetUserBusinessIdAsync();
        if (businessId == null) return Unauthorized();

        var source = await _menuRepository.GetSourceByIdAsync(id, businessId.Value);
        if (source == null) return NotFound();

        return Ok(source);
    }

    [HttpPost("upload-pdf")]
    public async Task<IActionResult> UploadPdf([FromForm] IFormFile file) {
        var businessId = await GetUserBusinessIdAsync();
        if (businessId == null) return Unauthorized();

        if (file == null || file.Length == 0) return BadRequest(new { Message = "Dosya seçilmedi." });
        if (file.Length > 10 * 1024 * 1024) return BadRequest(new { Message = "PDF boyutu en fazla 10 MB olabilir." });
        
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (extension != ".pdf") return BadRequest(new { Message = "Sadece PDF formatı desteklenir." });

        var publicPath = await SaveFileAsync(file, "sources");
        if (publicPath != null) {
            await _menuService.SaveMenuSourceAsync(businessId.Value, "PDF", null, publicPath, file.FileName);
        }

        return Ok(new { Message = "Menü dosyan başarıyla yüklendi." });
    }

    [HttpPost("upload-images")]
    public async Task<IActionResult> UploadImages([FromForm] List<IFormFile> files) {
        var businessId = await GetUserBusinessIdAsync();
        if (businessId == null) return Unauthorized();

        if (files == null || files.Count == 0) return BadRequest(new { Message = "Dosya seçilmedi." });

        int savedCount = 0;
        foreach (var file in files) {
            if (file.Length > 5 * 1024 * 1024) continue;
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (extension != ".jpg" && extension != ".jpeg" && extension != ".png" && extension != ".webp") continue;

            var publicPath = await SaveFileAsync(file, "sources");
            if (publicPath != null) {
                await _menuService.SaveMenuSourceAsync(businessId.Value, "IMAGE", null, publicPath, file.FileName);
                savedCount++;
            }
        }

        if (savedCount == 0) return BadRequest(new { Message = "Hiçbir fotoğraf yüklenemedi. Formatı veya boyutu kontrol edin." });

        return Ok(new { Message = "Menü fotoğrafların başarıyla yüklendi." });
    }

    [HttpPost("import-link")]
    public async Task<IActionResult> ImportLink([FromBody] ImportMenuLinkRequest request) {
        var businessId = await GetUserBusinessIdAsync();
        if (businessId == null) return Unauthorized();

        if (string.IsNullOrWhiteSpace(request.Url) || 
            (!request.Url.StartsWith("http://") && !request.Url.StartsWith("https://"))) {
            return BadRequest(new { Message = "Geçerli bir URL girin." });
        }

        await _menuService.SaveMenuSourceAsync(businessId.Value, "URL", request.Url, null, null);
        return Ok(new { Message = "Menü linkin başarıyla kaydedildi." });
    }

    private async Task<string?> SaveFileAsync(IFormFile file, string subFolder) {
        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp", ".pdf" };
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        
        if (!allowedExtensions.Contains(extension)) return null;

        var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "menu", subFolder);
        if (!Directory.Exists(uploadsFolder)) {
            Directory.CreateDirectory(uploadsFolder);
        }

        var uniqueFileName = Guid.NewGuid().ToString() + extension;
        var filePath = Path.Combine(uploadsFolder, uniqueFileName);

        using (var stream = new FileStream(filePath, FileMode.Create)) {
            await file.CopyToAsync(stream);
        }

        return $"/uploads/menu/{subFolder}/{uniqueFileName}";
    }
}
