using System.Data;
using System.Security.Cryptography;
using Dapper;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Yerbul.Domain.Email;
using Yerbul.Infrastructure.Data;
using Yerbul.Web.Services.Email;

namespace Yerbul.Web.Services;

/// <summary>
/// Shared password rules for registration, change and reset. They match the
/// checklist the sign-up form shows (bindPasswordRules / isPasswordValid in app.js).
/// </summary>
public static class PasswordRules {
    public const int MinLength = 8;
    public const int AdminMinLength = 16;
    public const string StrengthMessage =
        "Şifre en az 8 karakter olmalı ve en az 1 büyük harf, 1 sayı ve 1 özel karakter içermelidir.";

    /// <summary>Returns a user-facing error, or null when the password is acceptable.</summary>
    public static string? Validate(string? newPassword, string? confirmPassword, string role) {
        if (newPassword != confirmPassword) return "Yeni şifreler eşleşmiyor.";
        return ValidateStrength(newPassword, role);
    }

    /// <summary>Strength rules only, for forms without a confirmation field.</summary>
    public static string? ValidateStrength(string? password, string role) {
        if (string.IsNullOrWhiteSpace(password) || password.Length < MinLength ||
            !password.Any(char.IsUpper) || !password.Any(char.IsDigit) ||
            password.All(char.IsLetterOrDigit))
            return StrengthMessage;
        if (role == "admin" && password.Length < AdminMinLength) return "Admin şifresi en az 16 karakter olmalıdır.";
        return null;
    }
}

public enum PasswordResetOutcome { Success, InvalidToken, InvalidPassword }

public sealed record PasswordResetResult(PasswordResetOutcome Outcome, string? Error = null, int? UserId = null);

/// <summary>
/// Password reset (roadmap §3.1). The emailed token is 32 random bytes; only
/// its SHA-256 hash is stored. The reset URL travels to the outbox as a
/// sensitive, expiring parameter, so the database never sees it.
/// </summary>
public sealed class PasswordResetService {
    private const int MaxRequestsPerWindow = 3;
    private static readonly TimeSpan RequestWindow = TimeSpan.FromMinutes(15);

    private readonly IDbConnectionFactory _db;
    private readonly TransactionalEmailNotifier _notifier;
    private readonly IOptionsMonitor<EmailOptions> _emailOptions;
    private readonly IConfiguration _configuration;
    private readonly TimeProvider _clock;
    private readonly ILogger<PasswordResetService> _logger;

    public PasswordResetService(IDbConnectionFactory db, TransactionalEmailNotifier notifier,
        IOptionsMonitor<EmailOptions> emailOptions, IConfiguration configuration, TimeProvider clock,
        ILogger<PasswordResetService> logger) {
        _db = db;
        _notifier = notifier;
        _emailOptions = emailOptions;
        _configuration = configuration;
        _clock = clock;
        _logger = logger;
    }

    /// <summary>Reset links can only be delivered by email.</summary>
    public bool IsAvailable => _emailOptions.CurrentValue.IsDeliveryEnabled;

    private int ExpiryMinutes {
        get {
            var configured = _configuration.GetValue<int?>("PasswordReset:ExpiryMinutes") ?? 60;
            return Math.Clamp(configured, 5, Math.Max(5, _emailOptions.CurrentValue.Outbox.MaxSensitiveLifetimeMinutes));
        }
    }

    /// <summary>
    /// Issues a token and queues the email when the address belongs to an
    /// active account. Behaves the same for unknown addresses so callers can
    /// always answer with one generic message.
    /// </summary>
    public async Task RequestAsync(string email, string? ipAddress, CancellationToken cancellationToken) {
        if (!IsAvailable) return;
        var now = _clock.GetUtcNow().UtcDateTime;
        var expiryMinutes = ExpiryMinutes;
        var expiresAt = now.AddMinutes(expiryMinutes);
        var token = RandomNumberGenerator.GetBytes(32);

        long tokenId;
        int userId;
        using (var conn = _db.CreateConnection()) {
            var user = await conn.QuerySingleOrDefaultAsync<(int Id, bool IsActive)>(new CommandDefinition(
                "SELECT Id, IsActive FROM dbo.Users WHERE Email = @Email", new { Email = email.Trim() },
                cancellationToken: cancellationToken));
            if (user.Id == 0 || !user.IsActive) return;
            userId = user.Id;

            // Per-account cap so one address cannot be flooded from many IPs.
            var recent = await conn.ExecuteScalarAsync<int>(new CommandDefinition(
                "SELECT COUNT(*) FROM dbo.PasswordResetTokens WHERE UserId = @UserId AND IssuedAtUtc > @Since",
                new { UserId = userId, Since = now - RequestWindow }, cancellationToken: cancellationToken));
            if (recent >= MaxRequestsPerWindow) {
                _logger.LogInformation("Password reset request for user {UserId} skipped: per-account limit reached.", userId);
                return;
            }

            tokenId = await conn.QuerySingleAsync<long>(new CommandDefinition("""
                INSERT INTO dbo.PasswordResetTokens (UserId, TokenHash, IssuedAtUtc, ExpiresAtUtc, IssuedByIp)
                OUTPUT INSERTED.Id
                VALUES (@UserId, @TokenHash, @IssuedAt, @ExpiresAt, @Ip)
                """, new {
                    UserId = userId, TokenHash = SHA256.HashData(token), IssuedAt = now, ExpiresAt = expiresAt,
                    Ip = ipAddress is { Length: > 45 } ? ipAddress[..45] : ipAddress
                }, cancellationToken: cancellationToken));
        }

        var baseUrl = _emailOptions.CurrentValue.PublicBaseUrl.TrimEnd('/');
        var resetUrl = $"{baseUrl}/reset-password?token={WebEncoders.Base64UrlEncode(token)}";
        await _notifier.NotifyPasswordResetAsync(userId, tokenId, resetUrl, expiresAt, expiryMinutes);
    }

    /// <summary>
    /// Sets the new password if the token is valid, unexpired and unused. On
    /// success every outstanding token of the account is consumed and the
    /// security stamp rotates, which signs out all existing sessions. A
    /// rejected password leaves the token usable.
    /// </summary>
    public async Task<PasswordResetResult> ResetAsync(string? token, string? newPassword, string? confirmPassword,
        CancellationToken cancellationToken) {
        if (!TryDecode(token, out var tokenBytes)) return new(PasswordResetOutcome.InvalidToken);
        var now = _clock.GetUtcNow().UtcDateTime;

        using var conn = _db.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction(IsolationLevel.ReadCommitted);
        var row = await conn.QuerySingleOrDefaultAsync<(long Id, int UserId, string Role)>(new CommandDefinition("""
            SELECT t.Id, t.UserId, u.Role
            FROM dbo.PasswordResetTokens t WITH (UPDLOCK, ROWLOCK)
            JOIN dbo.Users u ON u.Id = t.UserId
            WHERE t.TokenHash = @TokenHash AND t.ConsumedAtUtc IS NULL AND t.ExpiresAtUtc > @Now AND u.IsActive = 1
            """, new { TokenHash = SHA256.HashData(tokenBytes), Now = now }, tx, cancellationToken: cancellationToken));
        if (row.Id == 0) return new(PasswordResetOutcome.InvalidToken);

        var error = PasswordRules.Validate(newPassword, confirmPassword, row.Role);
        if (error is not null) return new(PasswordResetOutcome.InvalidPassword, error);

        await conn.ExecuteAsync(new CommandDefinition("""
            UPDATE dbo.Users SET PasswordHash = @Hash, SecurityStamp = NEWID(), UpdatedAt = SYSUTCDATETIME(),
                EmailConfirmed = 1 -- using the emailed link proves the inbox
            WHERE Id = @UserId AND IsActive = 1;
            UPDATE dbo.PasswordResetTokens SET ConsumedAtUtc = @Now
            WHERE UserId = @UserId AND ConsumedAtUtc IS NULL;
            """, new { Hash = BCrypt.Net.BCrypt.HashPassword(newPassword), row.UserId, Now = now }, tx,
            cancellationToken: cancellationToken));
        tx.Commit();

        await _notifier.NotifyPasswordChangedAsync(row.UserId, now);
        return new(PasswordResetOutcome.Success, UserId: row.UserId);
    }

    private static bool TryDecode(string? token, out byte[] bytes) {
        bytes = Array.Empty<byte>();
        if (string.IsNullOrWhiteSpace(token) || token.Length > 64) return false;
        try {
            bytes = WebEncoders.Base64UrlDecode(token.Trim());
        } catch (FormatException) {
            return false;
        }
        return bytes.Length == 32;
    }
}
