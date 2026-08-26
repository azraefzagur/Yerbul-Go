using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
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

    public AuthController(IUserRepository userRepository, IProfileRepository profileRepository, IBusinessRepository businessRepository, IConfiguration configuration) {
        _userRepository = userRepository;
        _profileRepository = profileRepository;
        _businessRepository = businessRepository;
        _configuration = configuration;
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
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _profileRepository.AddAsync(profile);

        // 4. Create Business if account type is business
        if (request.AccountType == "business") {
            var business = new Business {
                OwnerUserId = userId,
                Name = !string.IsNullOrWhiteSpace(request.FullName) ? request.FullName + " İşletmesi" : "Yeni İşletme",
                Phone = request.Phone,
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
    
    [HttpPost("logout")]
    public IActionResult Logout() {
        Response.Cookies.Delete("X-Access-Token");
        return Ok(new { Message = "Çıkış yapıldı." });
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
}
