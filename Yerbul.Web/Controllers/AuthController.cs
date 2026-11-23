using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using Yerbul.Infrastructure.Data;
using Dapper;
using Yerbul.Domain.Entities;
using Yerbul.Domain;
using Yerbul.Domain.Interfaces;
using BCrypt.Net;
using System.Data;
using Microsoft.Data.SqlClient;
using Yerbul.Web.Controllers.Api;
using Yerbul.Web.Services;

namespace Yerbul.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase {
    
    private readonly IUserRepository _userRepository;
    private readonly IProfileRepository _profileRepository;
    private readonly IBusinessRepository _businessRepository;
    private readonly IConfiguration _configuration;
    private readonly IDbConnectionFactory _dbConnectionFactory;
    private readonly IWebHostEnvironment _env;
    private readonly BusinessAddressGeocoder _addressGeocoder;
    private readonly BusinessPinProofService _pinProof;

    public AuthController(IUserRepository userRepository, IProfileRepository profileRepository, IBusinessRepository businessRepository, IConfiguration configuration, IDbConnectionFactory dbConnectionFactory, IWebHostEnvironment env, BusinessAddressGeocoder addressGeocoder, BusinessPinProofService pinProof) {
        _userRepository = userRepository;
        _profileRepository = profileRepository;
        _businessRepository = businessRepository;
        _configuration = configuration;
        _dbConnectionFactory = dbConnectionFactory;
        _env = env;
        _addressGeocoder = addressGeocoder;
        _pinProof = pinProof;
    }

    private CookieOptions GetAuthCookieOptions() {
        var isDevelopment = _env.IsDevelopment();
        return new CookieOptions {
            HttpOnly = true,
            Secure = !isDevelopment || Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            Expires = DateTime.UtcNow.AddMinutes(Convert.ToDouble(_configuration["JwtSettings:ExpiryMinutes"]))
        };
    }

    private CookieOptions GetDeleteCookieOptions() {
        var isDevelopment = _env.IsDevelopment();
        return new CookieOptions {
            HttpOnly = true,
            Secure = !isDevelopment || Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            Path = "/"
        };
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request) {
        if (request.AccountType != "individual" && request.AccountType != "business") {
            return BadRequest(new { Message = "Geçersiz hesap türü." });
        }
        // 1. Check if user exists
        var existingUser = await _userRepository.GetByEmailAsync(request.Email);
        if (existingUser != null) {
            var missingProfile = await _profileRepository.GetByUserIdAsync(existingUser.Id) is null;
            var missingBusiness = request.AccountType == "business" &&
                await _businessRepository.GetByOwnerIdAsync(existingUser.Id) is null;
            if (existingUser.Role != (request.AccountType == "business" ? "business_owner" : "user") ||
                !BCrypt.Net.BCrypt.Verify(request.Password, existingUser.PasswordHash) ||
                (!missingProfile && !missingBusiness))
                return BadRequest(new { Message = "Bu e-posta adresi zaten kullanımda." });
        }

        BusinessGeocodeResult? registrationLocation = null;
        BusinessGeocodeFailure? locationFailure = null;
        if (request.AccountType == "business") {
            if (request.CategoryId == null)
                return BadRequest(new { Message = "İşletme kategorisi seçilmesi zorunludur." });
            using var checkConnection = _dbConnectionFactory.CreateConnection();
            var categoryValid = await checkConnection.QuerySingleAsync<bool>(
                "SELECT CAST(COUNT(1) AS BIT) FROM Categories WHERE Id = @Id AND IsActive = 1",
                new { Id = request.CategoryId.Value });
            if (!categoryValid) return BadRequest(new { Message = "Geçersiz veya pasif bir kategori seçtiniz." });
            if (request.ManualPinSelected && (!request.Latitude.HasValue || !request.Longitude.HasValue ||
                request.Latitude is < 35 or > 43 || request.Longitude is < 25 or > 45))
                return BadRequest(new { Message = "Seçilen harita pini geçersiz. Konumu yeniden seçin." });
            if (request.ManualPinSelected && !string.IsNullOrWhiteSpace(request.Address))
                registrationLocation = new(request.Latitude!.Value, request.Longitude!.Value);
            else if (!string.IsNullOrWhiteSpace(request.PinProof)) {
                var proofCityId = int.TryParse(request.CityId, out var cityId) ? cityId : (int?)null;
                var proofDistrictId = int.TryParse(request.DistrictId, out var districtId) ? districtId : (int?)null;
                if (!_pinProof.Matches(request.PinProof, request.Address, proofCityId, proofDistrictId,
                    request.Latitude, request.Longitude))
                    return Conflict(new { Message = "Adres veya harita pini değişti. Son konumu yeniden arayıp kaydedin." });
                registrationLocation = new(request.Latitude!.Value, request.Longitude!.Value);
            }
            else if (!string.IsNullOrWhiteSpace(request.Address)) {
                var cityId = int.TryParse(request.CityId, out var parsedCityId) ? parsedCityId : (int?)null;
                var districtId = int.TryParse(request.DistrictId, out var parsedDistrictId) ? parsedDistrictId : (int?)null;
                var cityName = cityId.HasValue ? await checkConnection.QuerySingleOrDefaultAsync<string>(
                    "SELECT Name FROM Cities WHERE Id = @Id", new { Id = cityId }) : null;
                var districtName = districtId.HasValue ? await checkConnection.QuerySingleOrDefaultAsync<string>(
                    "SELECT Name FROM Districts WHERE Id = @Id AND CityId = @CityId",
                    new { Id = districtId, CityId = cityId }) : null;
                if (cityId.HasValue && cityName is null || districtId.HasValue && districtName is null)
                    return BadRequest(new { Message = "İl veya ilçe seçimi geçersiz." });
                var resolved = await _addressGeocoder.ResolveForPinAsync(
                    new BusinessAddress(request.Address, cityName, districtName), HttpContext.RequestAborted);
                var saveable = resolved.Precision is BusinessGeocodePrecision.Building or BusinessGeocodePrecision.Street;
                if (saveable && request.Latitude.HasValue && request.Longitude.HasValue &&
                    (Math.Abs(request.Latitude.Value - resolved.Location!.Latitude) > 0.00001m ||
                     Math.Abs(request.Longitude.Value - resolved.Location.Longitude) > 0.00001m))
                    return Conflict(new { Message = "Adres arama sonucu değişti. Son konumu yeniden kontrol edin." });
                registrationLocation = saveable
                    ? new(request.Latitude ?? resolved.Location!.Latitude, request.Longitude ?? resolved.Location!.Longitude)
                    : null;
                if (!saveable) locationFailure = resolved.Failure == BusinessGeocodeFailure.None
                    ? BusinessGeocodeFailure.Ambiguous : resolved.Failure;
            }
        }

        // 2. Hash password and create User
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);
        var user = new User {
            Email = request.Email,
            PasswordHash = passwordHash,
            Role = request.AccountType == "business" ? "business_owner" : "user",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            IsActive = true,
            EmailConfirmed = false
        };

        using var registrationConnection = _dbConnectionFactory.CreateConnection();
        registrationConnection.Open();
        using var registrationTransaction = registrationConnection.BeginTransaction(IsolationLevel.Serializable);
        try {
        var persistedUser = await registrationConnection.QuerySingleOrDefaultAsync<User>(
            "SELECT * FROM Users WITH (UPDLOCK, HOLDLOCK) WHERE Email = @Email",
            new { request.Email }, registrationTransaction);
        if (persistedUser != null) {
            if (persistedUser.Role != user.Role ||
                !BCrypt.Net.BCrypt.Verify(request.Password, persistedUser.PasswordHash))
                return BadRequest(new { Message = "Bu e-posta adresi zaten kullanımda." });
            user = persistedUser;
        } else {
            user.Id = await registrationConnection.QuerySingleAsync<int>(@"
INSERT INTO Users (Email, PasswordHash, Role, PreferredLang, EmailConfirmed, IsActive, CreatedAt, UpdatedAt)
OUTPUT INSERTED.Id
VALUES (@Email, @PasswordHash, @Role, @PreferredLang, @EmailConfirmed, @IsActive, @CreatedAt, @UpdatedAt)", user, registrationTransaction);
        }
        var userId = user.Id;
        var hasProfile = await registrationConnection.ExecuteScalarAsync<bool>(
            "SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM Profiles WHERE UserId = @UserId) THEN 1 ELSE 0 END AS BIT)",
            new { UserId = userId }, registrationTransaction);
        var hasBusiness = request.AccountType == "business" && await registrationConnection.ExecuteScalarAsync<bool>(
            "SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM Businesses WHERE OwnerUserId = @UserId) THEN 1 ELSE 0 END AS BIT)",
            new { UserId = userId }, registrationTransaction);
        if (persistedUser != null && hasProfile && (request.AccountType != "business" || hasBusiness))
            return BadRequest(new { Message = "Bu e-posta adresi zaten kullanımda." });

        // 3. Create Profile
        var profile = new Profile {
            UserId = userId,
            AccountType = request.AccountType ?? "individual",
            FullName = request.FullName,
            Phone = request.Phone,
            City = request.City,
            District = request.District,
            TaxNumber = request.TaxNumber,
            TaxOffice = request.TaxOffice,
            TaxCity = request.TaxCity,
            TcKimlikNo = request.TcKimlikNo,
            BusinessType = request.BusinessType,
            Preferences = request.Preferences?.ValueKind != System.Text.Json.JsonValueKind.Undefined && request.Preferences?.ValueKind != System.Text.Json.JsonValueKind.Null ? System.Text.Json.JsonSerializer.Serialize(request.Preferences) : null,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        if (!hasProfile) await registrationConnection.ExecuteAsync(@"
INSERT INTO Profiles (UserId, MembershipNumber, AccountType, FullName, Phone, City, District,
    TaxNumber, TaxOffice, TaxCity, TcKimlikNo, BusinessType, Preferences, AvatarKey, CreatedAt, UpdatedAt)
VALUES (@UserId, NEXT VALUE FOR seq_MembershipNumber, @AccountType, @FullName, @Phone, @City, @District,
    @TaxNumber, @TaxOffice, @TaxCity, @TcKimlikNo, @BusinessType, @Preferences, @AvatarKey, @CreatedAt, @UpdatedAt)", profile, registrationTransaction);

        // 4. Create Business if account type is business
        var createdBusiness = false;
        if (request.AccountType == "business" && !hasBusiness) {
            var business = new Business {
                OwnerUserId = userId,
                Name = !string.IsNullOrWhiteSpace(request.BusinessName) ? request.BusinessName : "Yeni İşletme",
                Phone = request.Phone,
                Address = request.Address,
                CategoryId = request.CategoryId,
                CityId = int.TryParse(request.CityId, out var cid) ? cid : null,
                DistrictId = int.TryParse(request.DistrictId, out var did) ? did : null,
                Latitude = registrationLocation?.Latitude,
                Longitude = registrationLocation?.Longitude,
                OriginalLang = "tr",
                WorkingDays = "Pzt,Sal,Çar,Per,Cum,Cmt",
            };
            await registrationConnection.ExecuteAsync(@"
INSERT INTO Businesses (OwnerUserId, CategoryId, Name, Description, OriginalLang, Phone, Address,
    CityId, DistrictId, NeighborhoodId, Latitude, Longitude, IsApproved, IsActive, CreatedAt, UpdatedAt)
VALUES (@OwnerUserId, @CategoryId, @Name, @Description, @OriginalLang, @Phone, @Address,
    @CityId, @DistrictId, @NeighborhoodId, @Latitude, @Longitude, @IsApproved, @IsActive, @CreatedAt, @UpdatedAt)",
                business, registrationTransaction);
            createdBusiness = true;
        }
        registrationTransaction.Commit();

        // 5. Generate JWT
        var token = GenerateJwtToken(user);
        
        Response.Cookies.Append("X-Access-Token", token, GetAuthCookieOptions());

        return Ok(new { Message = "Kayıt başarılı.", Token = token,
            LocationWarning = createdBusiness && locationFailure.HasValue
                ? "Hesap ve adres kaydedildi; konum bulunamadı. " + BusinessAddressGeocoder.FailureMessage(locationFailure.Value)
                : null });
        } catch (SqlException ex) when (ex.Number is 2601 or 2627) {
            return Conflict(new { Message = "Bu e-posta, telefon veya kimlik bilgisiyle kayıt zaten var. Giriş yapın ya da bilgilerinizi kontrol edin." });
        }
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request) {
        var user = await _userRepository.GetByEmailAsync(request.Email);
        if (user == null || !user.IsActive || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash)) {
            return Unauthorized(new { Message = "E-posta veya şifre hatalı." });
        }

        var token = GenerateJwtToken(user);
        
        Response.Cookies.Append("X-Access-Token", token, GetAuthCookieOptions());

        // The server chooses the destination from the persisted role. Never expose an admin JWT in JSON.
        return user.Role == "admin"
            ? Ok(new { Message = "Giriş başarılı.", RedirectUrl = "/admin" })
            : Ok(new { Message = "Giriş başarılı.", Token = token, RedirectUrl = "/" });
    }
    

    [Microsoft.AspNetCore.Authorization.Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> GetMyProfile() {
        var userIdStr = (User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value ?? User.FindFirst("sub")?.Value);
        if (!int.TryParse(userIdStr, out var userId)) return Unauthorized();

        var appUser = await _userRepository.GetByIdAsync(userId);
        if (appUser == null || !appUser.IsActive) return Unauthorized();
        if (appUser.Role == "admin") return Ok(new { Role = "admin", RedirectUrl = "/admin" });

        var profile = await _profileRepository.GetByUserIdAsync(userId);
        if (profile == null) return NotFound();

        var token = appUser != null ? GenerateJwtToken(appUser) : null;
        if (!string.IsNullOrEmpty(token)) {
            Response.Cookies.Append("X-Access-Token", token, GetAuthCookieOptions());
        }

        return Ok(new {
            Id = profile.Id,
            UserId = profile.UserId,
            MembershipNumber = profile.MembershipNumber,
            AccountType = profile.AccountType,
            FullName = profile.FullName,
            Phone = profile.Phone,
            City = profile.City,
            District = profile.District,
            TaxNumber = profile.TaxNumber,
            TaxOffice = profile.TaxOffice,
            TaxCity = profile.TaxCity,
            TcKimlikNo = profile.TcKimlikNo,
            BusinessType = profile.BusinessType,
            Preferences = profile.Preferences,
            AvatarKey = profile.AvatarKey,
            CreatedAt = profile.CreatedAt,
            UpdatedAt = profile.UpdatedAt,
            Email = appUser?.Email,
            Token = token
        });
    }

    [Microsoft.AspNetCore.Authorization.Authorize]
    [HttpPut("me/preferences")]
    public async Task<IActionResult> UpdateMyPreferences([FromBody] System.Text.Json.JsonElement preferences) {
        var userIdStr = (User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? (User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value));
        if (!int.TryParse(userIdStr, out var userId)) return Unauthorized();

        var profile = await _profileRepository.GetByUserIdAsync(userId);
        if (profile == null) return NotFound();

        profile.Preferences = preferences.ValueKind != System.Text.Json.JsonValueKind.Undefined && preferences.ValueKind != System.Text.Json.JsonValueKind.Null ? System.Text.Json.JsonSerializer.Serialize(preferences) : null;
        profile.UpdatedAt = DateTime.UtcNow;

        await _profileRepository.UpdateAsync(profile);

        return Ok(new { Message = "Tercihler güncellendi." });
    }

    [HttpPost("logout")]
    public IActionResult Logout() {
        Response.Cookies.Delete("X-Access-Token", GetDeleteCookieOptions());
        return Ok(new { Message = "Çıkış yapıldı." });
    }

    
    [Microsoft.AspNetCore.Authorization.Authorize]
    [HttpPut("me/profile")]
    public async Task<IActionResult> UpdateMyProfile([FromBody] UpdateProfileRequest request) {
        var userIdStr = (User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value);
        if (!int.TryParse(userIdStr, out var userId)) return Unauthorized();

        var profile = await _profileRepository.GetByUserIdAsync(userId);
        if (profile == null) return NotFound();

        profile.FullName = request.FullName;
        profile.Phone = request.Phone;
        profile.City = request.City;
        profile.District = request.District;
        profile.TaxNumber = request.TaxNumber;
        profile.TaxOffice = request.TaxOffice;
        profile.TaxCity = request.TaxCity;
        profile.TcKimlikNo = request.TcKimlikNo;
        profile.BusinessType = request.BusinessType;
        
        if (request.AvatarKey != null) {
            var validAvatars = new[] { "avatar-1", "avatar-2", "avatar-3", "avatar-4", "avatar-5", "avatar-6", "avatar-7", "avatar-8" };
            if (validAvatars.Contains(request.AvatarKey) || request.AvatarKey == "") {
                profile.AvatarKey = request.AvatarKey == "" ? null : request.AvatarKey;
            } else {
                return BadRequest(new { Message = "Geçersiz avatar seçimi." });
            }
        }
        
        profile.UpdatedAt = DateTime.UtcNow;

        await _profileRepository.UpdateAsync(profile);

        return Ok(new { Message = "Yetkili bilgileri güncellendi." });
    }

    [Microsoft.AspNetCore.Authorization.Authorize]
    [HttpPut("me/email")]
    public async Task<IActionResult> UpdateMyEmail([FromBody] UpdateEmailRequest request) {
        var userIdStr = (User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value);
        if (!int.TryParse(userIdStr, out var userId)) return Unauthorized();

        if (string.IsNullOrWhiteSpace(request.NewEmail)) return BadRequest(new { Message = "Geçersiz e-posta." });
        
        var existing = await _userRepository.GetByEmailAsync(request.NewEmail);
        if (existing != null && existing.Id != userId) return BadRequest(new { Message = "Bu e-posta adresi kullanımda." });

        var user = await _userRepository.GetByIdAsync(userId);
        if (user == null) return NotFound();

        user.Email = request.NewEmail;
        user.UpdatedAt = DateTime.UtcNow;
        await _userRepository.UpdateAsync(user);

        return Ok(new { Message = "E-posta adresiniz güncellendi." });
    }

    [Microsoft.AspNetCore.Authorization.Authorize]
    [HttpPut("me/password")]
    public async Task<IActionResult> UpdateMyPassword([FromBody] UpdatePasswordRequest request) {
        var userIdStr = (User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value);
        if (!int.TryParse(userIdStr, out var userId)) return Unauthorized();

        if (request.NewPassword != request.ConfirmPassword) return BadRequest(new { Message = "Yeni şifreler eşleşmiyor." });
        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 6) return BadRequest(new { Message = "Şifre en az 6 karakter olmalıdır." });

        var user = await _userRepository.GetByIdAsync(userId);
        if (user == null) return NotFound();
        if (!user.IsActive) return Unauthorized();
        if (user.Role == "admin" && request.NewPassword.Length < 16) {
            return BadRequest(new { Message = "Admin şifresi en az 16 karakter olmalıdır." });
        }

        if (string.IsNullOrEmpty(request.CurrentPassword) || !BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash)) {
            return BadRequest(new { Message = "Mevcut şifreniz hatalı." });
        }

        var newHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        var updated = await _userRepository.UpdatePasswordHashAsync(userId, user.PasswordHash, newHash);
        if (!updated) return Conflict(new { Message = "Şifre güncellenemedi. Hesap durumunuzu ve mevcut şifrenizi tekrar kontrol edin." });

        return Ok(new { Message = "Şifreniz güncellendi." });
    }

    private string GenerateJwtToken(User user) {
        var jwtSettings = _configuration.GetSection("JwtSettings");
        var secretKey = jwtSettings["Secret"]!;
        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var claims = new[] {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: jwtSettings["Issuer"],
            audience: jwtSettings["Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(Convert.ToDouble(jwtSettings["ExpiryMinutes"])),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
    [Microsoft.AspNetCore.Authorization.Authorize]
    [HttpGet("me/favorites/campaigns")]
    public async Task<IActionResult> GetMyFavoriteCampaigns() {
        Console.WriteLine($"[DEBUG] GetMyFavoriteCampaigns Hit. IsAuthenticated: {User.Identity?.IsAuthenticated}");
        foreach(var claim in User.Claims) {
            Console.WriteLine($"[DEBUG] Claim: {claim.Type} = {claim.Value}");
        }

        var userIdStr = (User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value);
        Console.WriteLine($"[DEBUG] Parsed userIdStr: {userIdStr}");
        
        if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out int userId)) {
            Console.WriteLine("[DEBUG] Unauthorized - Missing or invalid userId");
            return Unauthorized();
        }

        using var conn = _dbConnectionFactory.CreateConnection();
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
            FROM Favorites f
            JOIN Campaigns c ON f.CampaignId = c.Id
            JOIN Businesses b ON c.BusinessId = b.Id
            LEFT JOIN Categories cat ON b.CategoryId = cat.Id
            WHERE f.UserId = @UserId AND " + CampaignVisibilitySql.Predicate + @"
            ORDER BY f.CreatedAt DESC";
            
        var campaigns = await conn.QueryAsync<CampaignDto>(sql, new { UserId = userId, Today = TurkeyClock.Today() });
        return Ok(campaigns);
    }

    [Microsoft.AspNetCore.Authorization.Authorize]
    [HttpPost("me/favorites/campaigns")]
    public async Task<IActionResult> AddFavoriteCampaign([FromBody] SaveCampaignRequest req) {
        Console.WriteLine($"[DEBUG] AddFavoriteCampaign Hit. IsAuthenticated: {User.Identity?.IsAuthenticated}");
        var userIdStr = (User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? (User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value));
        if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out int userId)) {
            Console.WriteLine($"[DEBUG] AddFavoriteCampaign Unauthorized: userIdStr={userIdStr}");
            return Unauthorized();
        }

        using var conn = _dbConnectionFactory.CreateConnection();
        if (req.CampaignId <= 0) return BadRequest(new { Message = "Geçersiz kampanya." });
        var visible = await conn.ExecuteScalarAsync<bool>(@"
            SELECT CAST(CASE WHEN EXISTS (
                SELECT 1 FROM Campaigns c
                JOIN Businesses b ON b.Id = c.BusinessId
                WHERE c.Id = @CampaignId AND " + CampaignVisibilitySql.Predicate + @"
            ) THEN 1 ELSE 0 END AS bit)", new { req.CampaignId, Today = TurkeyClock.Today() });
        if (!visible) return NotFound(new { Message = "Kampanya bulunamadı." });
        var exists = await conn.ExecuteScalarAsync<bool>("SELECT CASE WHEN EXISTS (SELECT 1 FROM Favorites WHERE UserId = @UserId AND CampaignId = @CampaignId) THEN 1 ELSE 0 END", new { UserId = userId, CampaignId = req.CampaignId });
        
        if (!exists) {
            await conn.ExecuteAsync("INSERT INTO Favorites (UserId, CampaignId, CreatedAt) VALUES (@UserId, @CampaignId, GETUTCDATE())", new { UserId = userId, CampaignId = req.CampaignId });
        }
        return Ok(new { Message = "Kampanya kaydedildi." });
    }

    [Microsoft.AspNetCore.Authorization.Authorize]
    [HttpDelete("me/favorites/campaigns/{id}")]
    public async Task<IActionResult> RemoveFavoriteCampaign(int id) {
        Console.WriteLine($"[DEBUG] RemoveFavoriteCampaign Hit. IsAuthenticated: {User.Identity?.IsAuthenticated}");
        var userIdStr = (User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? (User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value));
        if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out int userId)) {
            Console.WriteLine($"[DEBUG] RemoveFavoriteCampaign Unauthorized: userIdStr={userIdStr}");
            return Unauthorized();
        }

        using var conn = _dbConnectionFactory.CreateConnection();
        await conn.ExecuteAsync("DELETE FROM Favorites WHERE UserId = @UserId AND CampaignId = @CampaignId", new { UserId = userId, CampaignId = id });
        
        return Ok(new { Message = "Kampanya kaydedilenlerden çıkarıldı." });
    }
}

public class SaveCampaignRequest {
    public int CampaignId { get; set; }
}

public class LoginRequest {
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class RegisterRequest {
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string AccountType { get; set; } = "individual"; // "individual" or "business"
    public string? FullName { get; set; }
    public string? BusinessName { get; set; }
    public string? Address { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public bool ManualPinSelected { get; set; }
    public string? PinProof { get; set; }
    public int? CategoryId { get; set; }
    public string? Phone { get; set; }
    public string? City { get; set; }
    public string? CityId { get; set; }
    public string? District { get; set; }
    public string? DistrictId { get; set; }
    public string? TaxNumber { get; set; }
    public string? TaxOffice { get; set; }
    public string? TaxCity { get; set; }
    public string? TcKimlikNo { get; set; }
    public string? BusinessType { get; set; }
    public System.Text.Json.JsonElement? Preferences { get; set; }
}

public class UpdateProfileRequest {
    public string? FullName { get; set; }
    public string? Phone { get; set; }
    public string? City { get; set; }
    public string? District { get; set; }
    public string? TaxNumber { get; set; }
    public string? TaxOffice { get; set; }
    public string? TaxCity { get; set; }
    public string? TcKimlikNo { get; set; }
    public string? BusinessType { get; set; }
    public string? AvatarKey { get; set; }
}

public class UpdateEmailRequest {
    public string NewEmail { get; set; } = string.Empty;
}

public class UpdatePasswordRequest {
    public string CurrentPassword { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
    public string ConfirmPassword { get; set; } = string.Empty;
}
