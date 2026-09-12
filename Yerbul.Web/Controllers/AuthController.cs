using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Yerbul.Infrastructure.Data;
using Dapper;
using Yerbul.Domain.Entities;
using Yerbul.Domain.Interfaces;
using BCrypt.Net;

namespace Yerbul.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase {
    
    private readonly IUserRepository _userRepository;
    private readonly IProfileRepository _profileRepository;
    private readonly IBusinessRepository _businessRepository;
    private readonly IConfiguration _configuration;
    private readonly IDbConnectionFactory _dbConnectionFactory;

    public AuthController(IUserRepository userRepository, IProfileRepository profileRepository, IBusinessRepository businessRepository, IConfiguration configuration, IDbConnectionFactory dbConnectionFactory) {
        _userRepository = userRepository;
        _profileRepository = profileRepository;
        _businessRepository = businessRepository;
        _configuration = configuration;
        _dbConnectionFactory = dbConnectionFactory;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request) {
        // 1. Check if user exists
        var existingUser = await _userRepository.GetByEmailAsync(request.Email);
        if (existingUser != null) {
            return BadRequest(new { Message = "Bu e-posta adresi zaten kullanımda." });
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

        var userId = await _userRepository.AddAsync(user);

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

        await _profileRepository.AddAsync(profile);

        // 4. Create Business if account type is business
        if (request.AccountType == "business") {
            if (request.CategoryId == null) {
                return BadRequest(new { Message = "İşletme kategorisi seçilmesi zorunludur." });
            }
            using var conn = _dbConnectionFactory.CreateConnection();
            var isCategoryValid = await conn.QuerySingleOrDefaultAsync<bool>("SELECT CAST(COUNT(1) AS BIT) FROM Categories WHERE Id = @Id AND IsActive = 1", new { Id = request.CategoryId.Value });
            if (!isCategoryValid) {
                return BadRequest(new { Message = "Geçersiz veya pasif bir kategori seçtiniz." });
            }

            var business = new Business {
                OwnerUserId = userId,
                Name = !string.IsNullOrWhiteSpace(request.BusinessName) ? request.BusinessName : "Yeni İşletme",
                Phone = request.Phone,
                Address = request.Address,
                CategoryId = request.CategoryId,
                CityId = int.TryParse(request.CityId, out var cid) ? cid : null,
                DistrictId = int.TryParse(request.DistrictId, out var did) ? did : null,
                OriginalLang = "tr",
                WorkingDays = "Pzt,Sal,Çar,Per,Cum,Cmt",
            };
            await _businessRepository.AddAsync(business);
        }

        // 5. Generate JWT
        var token = GenerateJwtToken(user);
        
        Response.Cookies.Append("X-Access-Token", token, new CookieOptions {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = DateTime.UtcNow.AddMinutes(Convert.ToDouble(_configuration["JwtSettings:ExpiryMinutes"]))
        });

        return Ok(new { Message = "Kayıt başarılı.", Token = token });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request) {
        var user = await _userRepository.GetByEmailAsync(request.Email);
        if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash)) {
            return Unauthorized(new { Message = "E-posta veya şifre hatalı." });
        }

        var token = GenerateJwtToken(user);
        
        Response.Cookies.Append("X-Access-Token", token, new CookieOptions {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = DateTime.UtcNow.AddMinutes(Convert.ToDouble(_configuration["JwtSettings:ExpiryMinutes"]))
        });

        return Ok(new { Message = "Giriş başarılı.", Token = token });
    }
    

    [Microsoft.AspNetCore.Authorization.Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> GetMyProfile() {
        var userIdStr = (User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? (User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value));
        if (!int.TryParse(userIdStr, out var userId)) return Unauthorized();

        var profile = await _profileRepository.GetByUserIdAsync(userId);
        if (profile == null) return NotFound();

        var appUser = await _userRepository.GetByIdAsync(userId);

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
            CreatedAt = profile.CreatedAt,
            UpdatedAt = profile.UpdatedAt,
            Email = appUser?.Email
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
        Response.Cookies.Delete("X-Access-Token");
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

        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash)) {
            return BadRequest(new { Message = "Mevcut şifreniz hatalı." });
        }

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        user.UpdatedAt = DateTime.UtcNow;
        await _userRepository.UpdateAsync(user);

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
}

public class UpdateEmailRequest {
    public string NewEmail { get; set; } = string.Empty;
}

public class UpdatePasswordRequest {
    public string CurrentPassword { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
    public string ConfirmPassword { get; set; } = string.Empty;
}
