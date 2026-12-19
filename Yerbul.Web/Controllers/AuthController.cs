using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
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
using Yerbul.Web.Services.Email;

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
    private readonly TransactionalEmailNotifier _emailNotifier;

    public AuthController(IUserRepository userRepository, IProfileRepository profileRepository, IBusinessRepository businessRepository, IConfiguration configuration, IDbConnectionFactory dbConnectionFactory, IWebHostEnvironment env, BusinessAddressGeocoder addressGeocoder, BusinessPinProofService pinProof, TransactionalEmailNotifier emailNotifier) {
        _userRepository = userRepository;
        _profileRepository = profileRepository;
        _businessRepository = businessRepository;
        _configuration = configuration;
        _dbConnectionFactory = dbConnectionFactory;
        _env = env;
        _addressGeocoder = addressGeocoder;
        _pinProof = pinProof;
        _emailNotifier = emailNotifier;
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

    [EnableRateLimiting("auth-register")]
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request,
        [FromServices] EmailVerificationService emailVerification) {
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
                return BadRequest(new { Message = "Bu e-posta adresi zaten kullanımda.", Code = "EMAIL_IN_USE" });
        }
        else {
            // New accounts must meet the checklist the sign-up form shows. A
            // half-finished registration resuming above keeps its original password.
            var passwordError = PasswordRules.ValidateStrength(request.Password, "user");
            if (passwordError is not null) return BadRequest(new { Message = passwordError, Code = "PASSWORD_INVALID" });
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
            EmailConfirmed = false,
            // Execution Phase 3: remember the UI language so emails use it.
            PreferredLang = request.PreferredLang is "tr" or "en" or "ar" ? request.PreferredLang : "tr"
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
INSERT INTO Users (Email, PasswordHash, Role, PreferredLang, EmailConfirmed, IsActive, CreatedAt, UpdatedAt, SecurityStamp)
OUTPUT INSERTED.Id
VALUES (@Email, @PasswordHash, @Role, @PreferredLang, @EmailConfirmed, @IsActive, @CreatedAt, @UpdatedAt, @SecurityStamp)", user, registrationTransaction);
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

        // Execution Phase 3: queue notification emails only after the commit.
        // The notifier never throws and is a no-op while email is disabled.
        // A new account gets the verification link; the welcome email follows
        // once the address is verified (EmailVerificationService.ConfirmAsync).
        var verificationSent = false;
        if (persistedUser == null) {
            try {
                verificationSent = await emailVerification.SendVerificationAsync(userId,
                    HttpContext.Connection.RemoteIpAddress?.ToString(), CancellationToken.None) == SendVerificationOutcome.Sent;
            } catch (Exception ex) {
                HttpContext.RequestServices.GetRequiredService<ILogger<AuthController>>()
                    .LogError(ex, "Queuing the verification email for user {UserId} failed; registration is unaffected.", userId);
            }
        }
        if (createdBusiness) await _emailNotifier.NotifyBusinessRegistrationReceivedAsync(userId);

        // 5. Generate JWT
        var token = GenerateJwtToken(user);
        
        Response.Cookies.Append("X-Access-Token", token, GetAuthCookieOptions());

        return Ok(new { Message = "Kayıt başarılı.", Token = token, VerificationSent = verificationSent,
            LocationWarning = createdBusiness && locationFailure.HasValue
                ? "Hesap ve adres kaydedildi; konum bulunamadı. " + BusinessAddressGeocoder.FailureMessage(locationFailure.Value)
                : null });
        } catch (SqlException ex) when (ex.Number is 2601 or 2627) {
            return Conflict(new { Message = "Bu e-posta, telefon veya kimlik bilgisiyle kayıt zaten var. Giriş yapın ya da bilgilerinizi kontrol edin." });
        }
    }

    [EnableRateLimiting("auth-login")]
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
    public async Task<IActionResult> GetMyProfile([FromServices] EmailVerificationService emailVerification) {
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
            EmailConfirmed = appUser?.EmailConfirmed ?? false,
            PendingEmail = await emailVerification.GetPendingEmailAsync(userId, HttpContext.RequestAborted),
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

    private const string EmailUnavailableMessage =
        "E-posta gönderimi şu anda kullanılamıyor. Lütfen daha sonra tekrar deneyin.";

    // Roadmap §3.2: the address changes only after the link sent to the NEW
    // address is used (POST email/confirm). Requires the current password.
    [Microsoft.AspNetCore.Authorization.Authorize]
    [EnableRateLimiting("auth-password")]
    [HttpPut("me/email")]
    public async Task<IActionResult> UpdateMyEmail([FromBody] UpdateEmailRequest request,
        [FromServices] EmailVerificationService emailVerification) {
        var userIdStr = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value;
        if (!int.TryParse(userIdStr, out var userId)) return Unauthorized();
        if (!emailVerification.IsAvailable)
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { Code = "EMAIL_UNAVAILABLE", Message = EmailUnavailableMessage });

        var outcome = await emailVerification.RequestChangeAsync(userId, request.CurrentPassword, request.NewEmail,
            HttpContext.Connection.RemoteIpAddress?.ToString(), HttpContext.RequestAborted);
        return outcome switch {
            EmailChangeRequestOutcome.Sent => Ok(new {
                Message = "Doğrulama bağlantısı yeni e-posta adresinize gönderildi. Bağlantıya tıklayana kadar mevcut adresiniz geçerli kalır."
            }),
            EmailChangeRequestOutcome.InvalidEmail => BadRequest(new { Code = "EMAIL_INVALID", Message = "Geçerli bir e-posta adresi girin." }),
            EmailChangeRequestOutcome.SameEmail => BadRequest(new { Code = "EMAIL_SAME", Message = "Yeni e-posta adresi mevcut adresinizle aynı." }),
            EmailChangeRequestOutcome.WrongPassword => BadRequest(new { Code = "PASSWORD_WRONG", Message = "Mevcut şifreniz hatalı." }),
            EmailChangeRequestOutcome.EmailInUse => Conflict(new { Code = "EMAIL_IN_USE", Message = "Bu e-posta adresi zaten kullanımda." }),
            EmailChangeRequestOutcome.TooManyRequests => StatusCode(StatusCodes.Status429TooManyRequests,
                new { Code = "RATE_LIMITED", Message = "Çok fazla istek gönderildi. Lütfen biraz sonra tekrar deneyin." }),
            EmailChangeRequestOutcome.Unavailable => StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { Code = "EMAIL_UNAVAILABLE", Message = EmailUnavailableMessage }),
            _ => Unauthorized()
        };
    }

    [Microsoft.AspNetCore.Authorization.Authorize]
    [EnableRateLimiting("auth-sensitive")]
    [HttpPost("email/verification")]
    public async Task<IActionResult> SendEmailVerification([FromServices] EmailVerificationService emailVerification) {
        var userIdStr = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value;
        if (!int.TryParse(userIdStr, out var userId)) return Unauthorized();

        var outcome = await emailVerification.SendVerificationAsync(userId,
            HttpContext.Connection.RemoteIpAddress?.ToString(), HttpContext.RequestAborted);
        return outcome switch {
            SendVerificationOutcome.Sent => Ok(new {
                Message = "Doğrulama bağlantısı e-posta adresinize gönderildi. Gelen kutunuzu ve istenmeyen klasörünü kontrol edin."
            }),
            SendVerificationOutcome.AlreadyVerified => Ok(new { Code = "ALREADY_VERIFIED", Message = "E-posta adresiniz zaten doğrulanmış." }),
            SendVerificationOutcome.TooManyRequests => StatusCode(StatusCodes.Status429TooManyRequests,
                new { Code = "RATE_LIMITED", Message = "Çok fazla istek gönderildi. Lütfen biraz sonra tekrar deneyin." }),
            SendVerificationOutcome.Unavailable => StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { Code = "EMAIL_UNAVAILABLE", Message = EmailUnavailableMessage }),
            _ => Unauthorized()
        };
    }

    // Used by the links in both the verification and the change email. Works
    // without a session so the link can be opened on any device.
    [AllowAnonymous]
    [EnableRateLimiting("auth-sensitive")]
    [HttpPost("email/confirm")]
    public async Task<IActionResult> ConfirmEmail([FromBody] ConfirmEmailRequest request,
        [FromServices] EmailVerificationService emailVerification) {
        var result = await emailVerification.ConfirmAsync(request.Token, HttpContext.RequestAborted);
        switch (result.Outcome) {
            case EmailConfirmOutcome.Verified:
                return Ok(new { Kind = "verified", Message = "E-posta adresiniz doğrulandı." });
            case EmailConfirmOutcome.Changed:
                // The stamp rotation signed out every session; drop this browser's cookie too.
                Response.Cookies.Delete("X-Access-Token", GetDeleteCookieOptions());
                return Ok(new { Kind = "changed", Message = "E-posta adresiniz güncellendi. Yeni adresinizle giriş yapabilirsiniz." });
            case EmailConfirmOutcome.EmailInUse:
                return Conflict(new { Code = "EMAIL_IN_USE", Message = "Bu e-posta adresi artık başka bir hesap tarafından kullanılıyor. Lütfen farklı bir adres deneyin." });
            default:
                return BadRequest(new {
                    Code = "EMAIL_TOKEN_INVALID",
                    Message = "Doğrulama bağlantısı geçersiz, kullanılmış veya süresi dolmuş. Lütfen yeni bir bağlantı isteyin."
                });
        }
    }

    [Microsoft.AspNetCore.Authorization.Authorize]
    [EnableRateLimiting("auth-password")]
    [HttpPut("me/password")]
    public async Task<IActionResult> UpdateMyPassword([FromBody] UpdatePasswordRequest request) {
        var userIdStr = (User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value);
        if (!int.TryParse(userIdStr, out var userId)) return Unauthorized();

        var user = await _userRepository.GetByIdAsync(userId);
        if (user == null) return NotFound();
        if (!user.IsActive) return Unauthorized();
        var passwordError = PasswordRules.Validate(request.NewPassword, request.ConfirmPassword, user.Role);
        if (passwordError is not null) return BadRequest(new { Message = passwordError });

        if (string.IsNullOrEmpty(request.CurrentPassword) || !BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash)) {
            return BadRequest(new { Message = "Mevcut şifreniz hatalı." });
        }

        var newHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        var newStamp = Guid.NewGuid();
        var updated = await _userRepository.UpdatePasswordHashAsync(userId, user.PasswordHash, newHash, newStamp);
        if (!updated) return Conflict(new { Message = "Şifre güncellenemedi. Hesap durumunuzu ve mevcut şifrenizi tekrar kontrol edin." });

        // The stamp rotation signs out every other session; keep this one signed in.
        user.SecurityStamp = newStamp;
        Response.Cookies.Append("X-Access-Token", GenerateJwtToken(user), GetAuthCookieOptions());
        await _emailNotifier.NotifyPasswordChangedAsync(userId, DateTime.UtcNow);

        return Ok(new { Message = "Şifreniz güncellendi." });
    }

    private const string PasswordResetRequestedMessage =
        "Bu e-posta adresiyle kayıtlı bir hesap varsa, şifre sıfırlama bağlantısı gönderildi. Gelen kutunuzu ve istenmeyen klasörünü kontrol edin.";

    // Roadmap §3.1. Always answers with the same message for known and unknown
    // addresses (no account enumeration). Per-IP limit via "auth-sensitive";
    // per-account limit inside PasswordResetService.
    [AllowAnonymous]
    [EnableRateLimiting("auth-sensitive")]
    [HttpPost("password/forgot")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request,
        [FromServices] PasswordResetService passwordReset) {
        if (!passwordReset.IsAvailable)
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new {
                Code = "PASSWORD_RESET_UNAVAILABLE",
                Message = "Şifre sıfırlama şu anda kullanılamıyor. Lütfen daha sonra tekrar deneyin."
            });
        var email = request.Email?.Trim();
        if (string.IsNullOrEmpty(email) || email.Length > 256 || !email.Contains('@'))
            return BadRequest(new { Message = "Geçerli bir e-posta adresi girin." });

        await passwordReset.RequestAsync(email, HttpContext.Connection.RemoteIpAddress?.ToString(), HttpContext.RequestAborted);
        return Ok(new { Message = PasswordResetRequestedMessage });
    }

    [AllowAnonymous]
    [EnableRateLimiting("auth-sensitive")]
    [HttpPost("password/reset")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request,
        [FromServices] PasswordResetService passwordReset) {
        var result = await passwordReset.ResetAsync(request.Token, request.NewPassword, request.ConfirmPassword,
            HttpContext.RequestAborted);
        switch (result.Outcome) {
            case PasswordResetOutcome.InvalidToken:
                return BadRequest(new {
                    Code = "RESET_TOKEN_INVALID",
                    Message = "Şifre sıfırlama bağlantısı geçersiz, kullanılmış veya süresi dolmuş. Lütfen yeni bir bağlantı isteyin."
                });
            case PasswordResetOutcome.InvalidPassword:
                return BadRequest(new { Code = "PASSWORD_INVALID", Message = result.Error });
        }

        // Every session was revoked by the stamp rotation; drop this browser's cookie too.
        Response.Cookies.Delete("X-Access-Token", GetDeleteCookieOptions());
        return Ok(new { Message = "Şifreniz güncellendi. Yeni şifrenizle giriş yapabilirsiniz." });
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
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(Yerbul.Web.Security.SqlAccountActiveValidator.SecurityStampClaim, user.SecurityStamp.ToString())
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
    public async Task<IActionResult> GetMyFavoriteCampaigns([FromQuery] double? latitude = null,
        [FromQuery] double? longitude = null) {
        if (latitude.HasValue != longitude.HasValue ||
            (latitude.HasValue && !PublicCampaignData.ValidCoordinates(latitude, longitude)))
            return BadRequest(new { Message = "Geçersiz konum." });
        var userIdStr = (User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value);
        
        if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out int userId)) {
            return Unauthorized();
        }

        using var conn = _dbConnectionFactory.CreateConnection();
        var sql = PublicCampaignData.Select + @"
            AND EXISTS (SELECT 1 FROM Favorites f WHERE f.UserId = @UserId AND f.CampaignId = c.Id)
            ORDER BY c.Id DESC";
            
        var campaigns = (await conn.QueryAsync<PublicCampaignDto>(sql,
            new { UserId = userId, Today = TurkeyClock.Today() })).ToList();
        PublicCampaignData.SetDistances(campaigns, latitude, longitude);
        return Ok(campaigns);
    }

    [Microsoft.AspNetCore.Authorization.Authorize]
    [HttpPost("me/favorites/campaigns")]
    public async Task<IActionResult> AddFavoriteCampaign([FromBody] SaveCampaignRequest req) {
        var userIdStr = (User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value);
        if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out int userId)) {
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
        await conn.ExecuteAsync(@"
            INSERT INTO Favorites (UserId, CampaignId, CreatedAt)
            SELECT @UserId, @CampaignId, GETUTCDATE()
            WHERE NOT EXISTS (SELECT 1 FROM Favorites WITH (UPDLOCK, HOLDLOCK)
                              WHERE UserId = @UserId AND CampaignId = @CampaignId)",
            new { UserId = userId, CampaignId = req.CampaignId });
        return Ok(new { Message = "Kampanya kaydedildi." });
    }

    [Microsoft.AspNetCore.Authorization.Authorize]
    [HttpDelete("me/favorites/campaigns/{id}")]
    public async Task<IActionResult> RemoveFavoriteCampaign(int id) {
        var userIdStr = (User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value);
        if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out int userId)) {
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
    /// <summary>UI language at registration (tr / en / ar); used for transactional emails.</summary>
    public string? PreferredLang { get; set; }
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
    public string CurrentPassword { get; set; } = string.Empty;
}

public class ConfirmEmailRequest {
    public string? Token { get; set; }
}

public class UpdatePasswordRequest {
    public string CurrentPassword { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class ForgotPasswordRequest {
    public string? Email { get; set; }
}

public class ResetPasswordRequest {
    public string? Token { get; set; }
    public string? NewPassword { get; set; }
    public string? ConfirmPassword { get; set; }
}
