using Microsoft.AspNetCore.Mvc;
using Yerbul.Domain.Interfaces;
using Yerbul.Domain.Entities;
using Yerbul.Domain;
using Yerbul.Web.Services;
using Yerbul.Web.Models;
using Yerbul.Infrastructure.Data;
using Yerbul.Application.Services;
using Dapper;
using System.Security.Cryptography;
using System.Text;
using System.Security.Claims;

namespace Yerbul.Web.Controllers.Api;

[ApiController]
[Route("api/[controller]")]
public class BusinessesController : ControllerBase {
    
    private readonly IBusinessRepository _businessRepository;
    private readonly ILocationRepository _locations;
    private readonly BusinessAddressGeocoder _addressGeocoder;
    private readonly BusinessPinProofService _pinProof;
    private readonly IDbConnectionFactory _connections;
    private readonly SubscriptionEntitlementService _subscriptions;
    private readonly IConfiguration _configuration;

    public BusinessesController(IBusinessRepository businessRepository, ILocationRepository locations,
        BusinessAddressGeocoder addressGeocoder, BusinessPinProofService pinProof,
        IDbConnectionFactory connections, SubscriptionEntitlementService subscriptions, IConfiguration configuration) {
        _businessRepository = businessRepository;
        _locations = locations;
        _addressGeocoder = addressGeocoder;
        _pinProof = pinProof;
        _connections = connections;
        _subscriptions = subscriptions;
        _configuration = configuration;
    }

    [HttpGet]
    public async Task<IActionResult> GetActiveBusinesses([FromQuery] int? cityId, [FromQuery] int? districtId, [FromQuery] int? categoryId, [FromQuery] string? search,
        [FromQuery] string? features = null) {
        var required = features?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? [];
        if (required.Length > BusinessFeatures.Keys.Length || required.Any(key => !BusinessFeatures.Keys.Contains(key)))
            return BadRequest(new { Message = "Geçersiz özellik filtresi." });
        var businesses = (await _businessRepository.GetAllActiveAsync(cityId, districtId, categoryId, search))
            .Where(b => BusinessFeatures.HasAll(b.Amenities, required)).ToArray();
        var plusIds = (await _subscriptions.GetActivePlusBusinessIdsAsync(
            businesses.Select(b => b.Id).ToArray(), HttpContext.RequestAborted)).ToHashSet();
        foreach (var business in businesses) business.IsPlus = plusIds.Contains(business.Id);
        return Ok(businesses.Select(PublicBusinessDto.From));
    }

    [HttpGet("geocode-preview")]
    public async Task<IActionResult> PreviewAddress([FromQuery] string? address, [FromQuery] int? cityId,
        [FromQuery] int? districtId, [FromQuery] int? neighborhoodId, [FromQuery] bool refresh = false) {
        if (string.IsNullOrWhiteSpace(address) || address.Length > 300 || !cityId.HasValue || !districtId.HasValue)
            return BadRequest(new { Message = "Açık adres, il ve ilçe girin." });
        var city = (await _locations.GetCitiesAsync()).FirstOrDefault(item => item.Id == cityId);
        var district = (await _locations.GetDistrictsByCityAsync(cityId.Value))
            .FirstOrDefault(item => item.Id == districtId);
        var neighborhood = neighborhoodId.HasValue
            ? (await _locations.GetNeighborhoodsByDistrictAsync(districtId.Value))
                .FirstOrDefault(item => item.Id == neighborhoodId)
            : null;
        if (city is null || district is null || neighborhoodId.HasValue && neighborhood is null)
            return BadRequest(new { Message = "İl, ilçe veya mahalle seçimi geçersiz." });
        var result = await _addressGeocoder.ResolveForPinAsync(
            new BusinessAddress(address.Trim(), city.Name, district.Name, neighborhood?.Name), HttpContext.RequestAborted,
            forceRefresh: refresh);
        return Ok(new { result.Location, Precision = result.Precision.ToString().ToLowerInvariant(),
            result.Bounds, Failure = result.Failure.ToString().ToLowerInvariant(),
            CanSavePin = result.Precision is BusinessGeocodePrecision.Building or BusinessGeocodePrecision.Street,
            PinProof = result.Precision is BusinessGeocodePrecision.Building or BusinessGeocodePrecision.Street
                ? _pinProof.Create(address, cityId.Value, districtId.Value, result) : null });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetBusiness(int id) {
        var business = await _businessRepository.GetByIdAsync(id);
        if (business == null || !business.IsActive || !business.IsApproved) return NotFound();
        business.IsPlus = await _subscriptions.HasPlusAsync(id, HttpContext.RequestAborted);
        using var connection = _connections.CreateConnection();
        business.Rating = await connection.ExecuteScalarAsync<decimal?>(@"
            SELECT CASE WHEN COUNT(*) >= 3 THEN AVG(scored.Score) END
            FROM Reviews r
            CROSS APPLY (
                SELECT TOP (1) a.ServiceScore, a.CleanlinessScore, a.PriceScore, a.AmbianceScore, a.FoodScore
                FROM ReviewSentimentAnalysis a
                WHERE a.ReviewId = r.Id AND NULLIF(LTRIM(RTRIM(a.RawAIResponse)), '') IS NOT NULL
                ORDER BY a.AnalyzedAt DESC, a.Id DESC
            ) analysis
            CROSS APPLY (
                SELECT AVG(v.Score) AS Score FROM (VALUES (analysis.ServiceScore),
                    (analysis.CleanlinessScore), (analysis.PriceScore),
                    (analysis.AmbianceScore), (analysis.FoodScore)) v(Score)
                WHERE v.Score BETWEEN 0 AND 10
            ) scored
            WHERE r.BusinessId = @BusinessId AND r.IsApproved = 1 AND scored.Score IS NOT NULL",
            new { BusinessId = id });
        return Ok(PublicBusinessDto.From(business));
    }

    [HttpPost("{id:int}/view")]
    public async Task<IActionResult> RecordProfileView(int id) {
        var business = await _businessRepository.GetByIdAsync(id);
        if (business == null || !business.IsActive || !business.IsApproved) return NotFound();
        var userId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub"), out var parsed) ? parsed : (int?)null;
        if (userId == business.OwnerUserId) return Ok(new { recorded = false });

        byte[]? anonymousKey = null;
        if (userId == null) {
            const string cookieName = "yb_view_session";
            var cookie = Request.Cookies[cookieName];
            if (!Guid.TryParse(cookie, out _)) {
                cookie = Guid.NewGuid().ToString("N");
                Response.Cookies.Append(cookieName, cookie, new CookieOptions {
                    HttpOnly = true, Secure = Request.IsHttps, SameSite = SameSiteMode.Lax,
                    MaxAge = TimeSpan.FromDays(1)
                });
            }
            anonymousKey = SHA256.HashData(Encoding.UTF8.GetBytes(cookie!));
        }
        var minutes = Math.Clamp(_configuration.GetValue("Analytics:BusinessViewDeduplicationMinutes", 30), 1, 1440);
        using var connection = _connections.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction(System.Data.IsolationLevel.Serializable);
        var recorded = await connection.ExecuteAsync(@"
            INSERT INTO dbo.BusinessViews(BusinessId, ViewerId, AnonymousViewerKey, ViewedAt)
            SELECT @BusinessId, @ViewerId, @AnonymousViewerKey, SYSUTCDATETIME()
            WHERE NOT EXISTS (
                SELECT 1 FROM dbo.BusinessViews WITH (UPDLOCK, HOLDLOCK)
                WHERE BusinessId = @BusinessId AND ViewedAt > DATEADD(MINUTE, -@Minutes, SYSUTCDATETIME())
                  AND ((@ViewerId IS NOT NULL AND ViewerId = @ViewerId)
                    OR (@ViewerId IS NULL AND AnonymousViewerKey = @AnonymousViewerKey)))",
            new { BusinessId = id, ViewerId = userId, AnonymousViewerKey = anonymousKey, Minutes = minutes }, transaction);
        transaction.Commit();
        return Ok(new { recorded = recorded == 1 });
    }

    [Microsoft.AspNetCore.Authorization.Authorize]
    [HttpGet("me/view-stats")]
    public async Task<IActionResult> GetMyViewStats() {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var userId))
            return Unauthorized();
        var business = await _businessRepository.GetByOwnerIdAsync(userId);
        if (business == null) return NotFound();
        using var connection = _connections.CreateConnection();
        var stats = await connection.QuerySingleAsync(@"
            SELECT COUNT(*) AS totalViews,
                   COUNT(DISTINCT ViewerId) AS knownUniqueViewers,
                   COUNT(DISTINCT AnonymousViewerKey) AS anonymousUniqueViewers,
                   SUM(CASE WHEN ViewedAt >= DATEADD(DAY, -1, SYSUTCDATETIME()) THEN 1 ELSE 0 END) AS last24Hours
            FROM dbo.BusinessViews WHERE BusinessId = @BusinessId", new { BusinessId = business.Id });

        // Last 7 days in Turkey time, oldest first, with empty days filled in.
        var today = TurkeyClock.Today();
        var firstDay = today.AddDays(-6);
        var offsetMinutes = (int)TurkeyClock.TimeZone.GetUtcOffset(DateTime.UtcNow).TotalMinutes;
        var firstDayUtc = DateTime.SpecifyKind(firstDay.AddMinutes(-offsetMinutes), DateTimeKind.Utc);
        var counts = (await connection.QueryAsync<(DateTime Day, int Views)>(@"
            SELECT CAST(DATEADD(MINUTE, @OffsetMinutes, ViewedAt) AS DATE) AS Day, COUNT(*) AS Views
            FROM dbo.BusinessViews
            WHERE BusinessId = @BusinessId AND ViewedAt >= @FirstDayUtc
            GROUP BY CAST(DATEADD(MINUTE, @OffsetMinutes, ViewedAt) AS DATE)",
            new { BusinessId = business.Id, OffsetMinutes = offsetMinutes, FirstDayUtc = firstDayUtc }))
            .ToDictionary(row => row.Day.Date, row => row.Views);
        var daily = Enumerable.Range(0, 7).Select(i => firstDay.AddDays(i))
            .Select(day => new { date = day.ToString("yyyy-MM-dd"), views = counts.GetValueOrDefault(day) });

        return Ok(new {
            totalViews = (int)stats.totalViews,
            knownUniqueViewers = (int)stats.knownUniqueViewers,
            anonymousUniqueViewers = (int)stats.anonymousUniqueViewers,
            last24Hours = (int?)stats.last24Hours ?? 0,
            daily
        });
    }

    [HttpGet("{id:int}/menu")]
    public async Task<IActionResult> GetBusinessMenu(int id, [FromServices] Yerbul.Domain.Interfaces.IMenuRepository menuRepository) {
        var business = await _businessRepository.GetByIdAsync(id);
        if (business == null || !business.IsActive || !business.IsApproved) return NotFound(new { Message = "İşletme bulunamadı." });

        var categories = await menuRepository.GetCategoriesByBusinessIdAsync(id);
        var categoriesWithItems = new System.Collections.Generic.List<object>();
        foreach (var cat in categories) {
            if (!cat.IsActive) continue;
            var items = await menuRepository.GetItemsByCategoryIdAsync(cat.Id, id);
            categoriesWithItems.Add(new {
                cat.Id, cat.Name, cat.ImageUrl, cat.SortOrder,
                Items = System.Linq.Enumerable.Select(items.Where(i => i.IsActive), i => new {
                    i.Id, i.Name, i.Description, i.Price, i.ImageUrl, i.SortOrder
                })
            });
        }

        return Ok(new {
            Categories = categoriesWithItems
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

    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "business_owner")]
    [HttpGet("me/saved-count")]
    public async Task<IActionResult> GetMySavedCount() {
        var userIdStr = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value;
        if (!int.TryParse(userIdStr, out var userId)) return Unauthorized();
        var business = await _businessRepository.GetByOwnerIdAsync(userId);
        if (business == null) return NotFound();
        using var connection = _connections.CreateConnection();
        var savedCount = await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM dbo.Favorites WHERE BusinessId = @BusinessId", new { BusinessId = business.Id });
        return Ok(new { savedCount });
    }

    [Microsoft.AspNetCore.Authorization.Authorize]
    [HttpPut("me")]
    public async Task<IActionResult> UpdateMyBusiness([FromBody] UpdateBusinessRequest request) {
        var userIdStr = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value;
        if (!int.TryParse(userIdStr, out var userId)) return Unauthorized();
        var business = await _businessRepository.GetByOwnerIdAsync(userId);
        if (business == null) return NotFound(new { Message = "İşletme bulunamadı." });
        if (!request.ExpectedUpdatedAt.HasValue || request.ExpectedUpdatedAt.Value.Ticks != business.UpdatedAt.Ticks)
            return Conflict(new { Message = "İşletme bilgileri başka bir kayıtta değişti. Sayfayı yenileyip tekrar deneyin." });

        var original = new Business {
            Id = business.Id, OwnerUserId = business.OwnerUserId, UpdatedAt = business.UpdatedAt,
            Address = business.Address, Latitude = business.Latitude, Longitude = business.Longitude,
            CityId = business.CityId, DistrictId = business.DistrictId, NeighborhoodId = business.NeighborhoodId
        };
        var address = request.Address?.Trim();
        var addressChanged = !string.Equals(address, business.Address?.Trim(), StringComparison.Ordinal) ||
            request.CityId != business.CityId || request.DistrictId != business.DistrictId ||
            request.NeighborhoodId != business.NeighborhoodId;
        var manualPin = request.ManualPinSelected;
        BusinessGeocodeFailure? locationFailure = null;
        if (request.Latitude.HasValue != request.Longitude.HasValue)
            return BadRequest(new { Message = "Pin için enlem ve boylam birlikte gönderilmelidir." });
        if (manualPin && (!request.Latitude.HasValue || !request.Longitude.HasValue ||
            request.Latitude is < 35 or > 43 || request.Longitude is < 25 or > 45 ||
            string.IsNullOrWhiteSpace(address)))
            return BadRequest(new { Message = "Seçilen harita pini geçersiz. Konumu yeniden seçin." });

        // A changed pin must never produce a successful response while retaining the old coordinates.
        if (!manualPin && !addressChanged && request.Latitude.HasValue &&
            (business.Latitude != request.Latitude || business.Longitude != request.Longitude))
            return Conflict(new { Message = "Harita pini değişmiş, ancak manuel seçim bilgisi eksik. Pini yeniden seçip kaydedin." });

        if (manualPin) {
            business.Latitude = request.Latitude;
            business.Longitude = request.Longitude;
        } else if (addressChanged || !business.Latitude.HasValue || !business.Longitude.HasValue) {
            if (string.IsNullOrWhiteSpace(address)) {
                business.Latitude = null;
                business.Longitude = null;
            } else {
                var cities = await _locations.GetCitiesAsync();
                var city = cities.FirstOrDefault(item => item.Id == request.CityId);
                var districts = request.CityId.HasValue
                    ? await _locations.GetDistrictsByCityAsync(request.CityId.Value)
                    : Enumerable.Empty<District>();
                var district = districts.FirstOrDefault(item => item.Id == request.DistrictId);
                var neighborhoods = request.DistrictId.HasValue
                    ? await _locations.GetNeighborhoodsByDistrictAsync(request.DistrictId.Value)
                    : Enumerable.Empty<Neighborhood>();
                var neighborhood = neighborhoods.FirstOrDefault(item => item.Id == request.NeighborhoodId);
                if (request.CityId.HasValue && city is null || request.DistrictId.HasValue && district is null ||
                    request.NeighborhoodId.HasValue && neighborhood is null)
                    return BadRequest(new { Message = "İl, ilçe veya mahalle seçimi geçersiz." });
                var resolved = await _addressGeocoder.ResolveForPinAsync(new BusinessAddress(
                    address, city?.Name, district?.Name, neighborhood?.Name), HttpContext.RequestAborted);
                var saveable = resolved.Precision is BusinessGeocodePrecision.Building or BusinessGeocodePrecision.Street;
                if (saveable && request.Latitude.HasValue && request.Longitude.HasValue &&
                    (Math.Abs(request.Latitude.Value - resolved.Location!.Latitude) > 0.00001m ||
                     Math.Abs(request.Longitude.Value - resolved.Location.Longitude) > 0.00001m))
                    return Conflict(new { Message = "Adres arama sonucu değişti. Son konumu yeniden kontrol edin." });
                business.Latitude = saveable ? request.Latitude ?? resolved.Location?.Latitude : null;
                business.Longitude = saveable ? request.Longitude ?? resolved.Location?.Longitude : null;
                if (!saveable) locationFailure = resolved.Failure == BusinessGeocodeFailure.None
                    ? BusinessGeocodeFailure.Ambiguous : resolved.Failure;
            }
        }

        if (request.CategoryId.HasValue) business.CategoryId = request.CategoryId;
        business.Name = request.Name ?? business.Name;
        business.Phone = request.Phone;
        business.Address = address;
        business.CityId = request.CityId;
        business.DistrictId = request.DistrictId;
        business.NeighborhoodId = request.NeighborhoodId;
        if (TimeSpan.TryParse(request.OpenTime, out var openTime)) business.OpenTime = openTime;
        else if (request.OpenTime == null || request.OpenTime == "") business.OpenTime = null;
        if (TimeSpan.TryParse(request.CloseTime, out var closeTime)) business.CloseTime = closeTime;
        else if (request.CloseTime == null || request.CloseTime == "") business.CloseTime = null;
        business.UpdatedAt = DateTime.UtcNow;
        if (!await _businessRepository.UpdateIfUnchangedAsync(business, original))
            return Conflict(new { Message = "Adres veya konum bu sırada değişti. Sayfayı yenileyip tekrar deneyin." });
        var saved = await _businessRepository.GetByIdAsync(business.Id);
        if (saved is null) return StatusCode(500, new { Message = "Kaydedilen işletme yeniden okunamadı." });
        return Ok(new { Message = "İşletme bilgileriniz güncellendi.", saved.Latitude, saved.Longitude,
            saved.UpdatedAt,
            LocationWarning = locationFailure.HasValue
                ? "Adres kaydedildi; konum bulunamadı. " + BusinessAddressGeocoder.FailureMessage(locationFailure.Value)
                : null });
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
        
        var updatedAt = await _businessRepository.UpdateImageAsync(business.Id, type, publicPath);
        return Ok(new { Message = "Görsel yüklendi.", Path = publicPath, UpdatedAt = updatedAt });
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
    public bool ManualPinSelected { get; set; }
    public DateTime? ExpectedUpdatedAt { get; set; }
    public string? OpenTime { get; set; }
    public string? CloseTime { get; set; }
}
