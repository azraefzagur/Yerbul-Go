using System.Data;
using System.Net.Mail;
using System.Security.Cryptography;
using Dapper;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using Yerbul.Domain.Email;
using Yerbul.Infrastructure.Data;
using Yerbul.Web.Services.Email;

namespace Yerbul.Web.Services;

public enum SendVerificationOutcome { Sent, Unavailable, AlreadyVerified, TooManyRequests, NotFound }

public enum EmailChangeRequestOutcome { Sent, Unavailable, InvalidEmail, SameEmail, WrongPassword, EmailInUse, TooManyRequests, NotFound }

public enum EmailConfirmOutcome { Verified, Changed, InvalidToken, EmailInUse }

public sealed record EmailConfirmResult(EmailConfirmOutcome Outcome, int? UserId = null);

/// <summary>
/// Email verification and verified email change (roadmap §3.2, migration 025).
/// Tokens are 32 random bytes; only their SHA-256 hash is stored and the
/// link travels to the outbox as a sensitive, expiring parameter, exactly as
/// in <see cref="PasswordResetService"/>.
///
/// Verification is soft: an unverified account is not blocked. A change of
/// address only happens when the link sent to the NEW address is used; it
/// then rotates the security stamp (signing out every session) and warns the
/// previous address.
/// </summary>
public sealed class EmailVerificationService {
    public const string PurposeVerify = "verify";
    public const string PurposeChange = "change";
    private const int MaxRequestsPerWindow = 3;
    private static readonly TimeSpan RequestWindow = TimeSpan.FromMinutes(15);
    /// <summary>Accounts older than this do not get a welcome email when they verify later.</summary>
    private static readonly TimeSpan WelcomeWindow = TimeSpan.FromDays(30);

    private readonly IDbConnectionFactory _db;
    private readonly TransactionalEmailNotifier _notifier;
    private readonly IOptionsMonitor<EmailOptions> _emailOptions;
    private readonly IConfiguration _configuration;
    private readonly TimeProvider _clock;
    private readonly ILogger<EmailVerificationService> _logger;

    public EmailVerificationService(IDbConnectionFactory db, TransactionalEmailNotifier notifier,
        IOptionsMonitor<EmailOptions> emailOptions, IConfiguration configuration, TimeProvider clock,
        ILogger<EmailVerificationService> logger) {
        _db = db;
        _notifier = notifier;
        _emailOptions = emailOptions;
        _configuration = configuration;
        _clock = clock;
        _logger = logger;
    }

    /// <summary>Links can only be delivered by email.</summary>
    public bool IsAvailable => _emailOptions.CurrentValue.IsDeliveryEnabled;

    private int Minutes(string key, int fallback) {
        var configured = _configuration.GetValue<int?>(key) ?? fallback;
        return Math.Clamp(configured, 5, Math.Max(5, _emailOptions.CurrentValue.Outbox.MaxSensitiveLifetimeMinutes));
    }

    private int VerifyExpiryMinutes => Minutes("EmailVerification:ExpiryMinutes", 1440);
    private int ChangeExpiryMinutes => Minutes("EmailVerification:ChangeExpiryMinutes", 60);

    /// <summary>Returns a normalized address, or null when it is not a plain, valid email.</summary>
    public static string? NormalizeEmail(string? email) {
        var trimmed = email?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > 256) return null;
        try {
            var parsed = new MailAddress(trimmed);
            // Reject display-name forms such as "Name <a@b.c>".
            return parsed.Address == trimmed && trimmed.IndexOf('@') > 0 ? trimmed : null;
        } catch (FormatException) {
            return null;
        }
    }

    /// <summary>Sends a verification link to the account's current address.</summary>
    public async Task<SendVerificationOutcome> SendVerificationAsync(int userId, string? ipAddress, CancellationToken cancellationToken) {
        if (!IsAvailable) return SendVerificationOutcome.Unavailable;
        var now = _clock.GetUtcNow().UtcDateTime;
        var expiryMinutes = VerifyExpiryMinutes;
        var expiresAt = now.AddMinutes(expiryMinutes);
        var token = RandomNumberGenerator.GetBytes(32);

        long tokenId;
        using (var conn = _db.CreateConnection()) {
            var user = await conn.QuerySingleOrDefaultAsync<(int Id, string Email, bool EmailConfirmed, bool IsActive)>(new CommandDefinition(
                "SELECT Id, Email, EmailConfirmed, IsActive FROM dbo.Users WHERE Id = @UserId", new { UserId = userId },
                cancellationToken: cancellationToken));
            if (user.Id == 0 || !user.IsActive) return SendVerificationOutcome.NotFound;
            if (user.EmailConfirmed) return SendVerificationOutcome.AlreadyVerified;
            if (await RecentCountAsync(conn, userId, PurposeVerify, now, cancellationToken) >= MaxRequestsPerWindow)
                return SendVerificationOutcome.TooManyRequests;

            tokenId = await InsertTokenAsync(conn, userId, PurposeVerify, user.Email, token, now, expiresAt, ipAddress, cancellationToken);
        }

        await _notifier.NotifyEmailVerificationAsync(userId, tokenId, BuildUrl(token), expiresAt, expiryMinutes);
        return SendVerificationOutcome.Sent;
    }

    /// <summary>
    /// Starts an email change: checks the current password and sends a link to
    /// the new address. Earlier pending change links stop working.
    /// </summary>
    public async Task<EmailChangeRequestOutcome> RequestChangeAsync(int userId, string? currentPassword, string? newEmail,
        string? ipAddress, CancellationToken cancellationToken) {
        if (!IsAvailable) return EmailChangeRequestOutcome.Unavailable;
        var normalized = NormalizeEmail(newEmail);
        if (normalized is null) return EmailChangeRequestOutcome.InvalidEmail;
        var now = _clock.GetUtcNow().UtcDateTime;
        var expiryMinutes = ChangeExpiryMinutes;
        var expiresAt = now.AddMinutes(expiryMinutes);
        var token = RandomNumberGenerator.GetBytes(32);

        long tokenId;
        using (var conn = _db.CreateConnection()) {
            var user = await conn.QuerySingleOrDefaultAsync<(int Id, string Email, string PasswordHash, bool IsActive)>(new CommandDefinition(
                "SELECT Id, Email, PasswordHash, IsActive FROM dbo.Users WHERE Id = @UserId", new { UserId = userId },
                cancellationToken: cancellationToken));
            if (user.Id == 0 || !user.IsActive) return EmailChangeRequestOutcome.NotFound;
            if (string.IsNullOrEmpty(currentPassword) || !BCrypt.Net.BCrypt.Verify(currentPassword, user.PasswordHash))
                return EmailChangeRequestOutcome.WrongPassword;
            if (string.Equals(user.Email, normalized, StringComparison.OrdinalIgnoreCase))
                return EmailChangeRequestOutcome.SameEmail;
            var taken = await conn.ExecuteScalarAsync<int>(new CommandDefinition(
                "SELECT COUNT(*) FROM dbo.Users WHERE Email = @Email AND Id <> @UserId",
                new { Email = normalized, UserId = userId }, cancellationToken: cancellationToken));
            if (taken > 0) return EmailChangeRequestOutcome.EmailInUse;
            if (await RecentCountAsync(conn, userId, PurposeChange, now, cancellationToken) >= MaxRequestsPerWindow)
                return EmailChangeRequestOutcome.TooManyRequests;

            await conn.ExecuteAsync(new CommandDefinition("""
                UPDATE dbo.EmailVerificationTokens SET ConsumedAtUtc = @Now
                WHERE UserId = @UserId AND Purpose = N'change' AND ConsumedAtUtc IS NULL
                """, new { UserId = userId, Now = now }, cancellationToken: cancellationToken));
            tokenId = await InsertTokenAsync(conn, userId, PurposeChange, normalized, token, now, expiresAt, ipAddress, cancellationToken);
        }

        await _notifier.NotifyEmailChangeVerificationAsync(userId, tokenId, normalized, BuildUrl(token), expiresAt, expiryMinutes);
        return EmailChangeRequestOutcome.Sent;
    }

    /// <summary>The address of the newest usable change link, shown as "pending" in the profile.</summary>
    public async Task<string?> GetPendingEmailAsync(int userId, CancellationToken cancellationToken) {
        using var conn = _db.CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<string?>(new CommandDefinition("""
            SELECT TOP (1) Email FROM dbo.EmailVerificationTokens
            WHERE UserId = @UserId AND Purpose = N'change' AND ConsumedAtUtc IS NULL AND ExpiresAtUtc > @Now
            ORDER BY IssuedAtUtc DESC
            """, new { UserId = userId, Now = _clock.GetUtcNow().UtcDateTime }, cancellationToken: cancellationToken));
    }

    /// <summary>Uses a link from either email. Single use; expired or superseded links are rejected.</summary>
    public async Task<EmailConfirmResult> ConfirmAsync(string? token, CancellationToken cancellationToken) {
        if (!TryDecode(token, out var tokenBytes)) return new(EmailConfirmOutcome.InvalidToken);
        var now = _clock.GetUtcNow().UtcDateTime;

        using var conn = _db.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction(IsolationLevel.ReadCommitted);
        var row = await conn.QuerySingleOrDefaultAsync<TokenRow>(new CommandDefinition("""
            SELECT t.Id, t.UserId, t.Purpose, t.Email AS TokenEmail, u.Email AS UserEmail, u.EmailConfirmed, u.CreatedAt
            FROM dbo.EmailVerificationTokens t WITH (UPDLOCK, ROWLOCK)
            JOIN dbo.Users u WITH (UPDLOCK, ROWLOCK) ON u.Id = t.UserId
            WHERE t.TokenHash = @TokenHash AND t.ConsumedAtUtc IS NULL AND t.ExpiresAtUtc > @Now AND u.IsActive = 1
            """, new { TokenHash = SHA256.HashData(tokenBytes), Now = now }, tx, cancellationToken: cancellationToken));
        if (row is null) return new(EmailConfirmOutcome.InvalidToken);

        if (row.Purpose == PurposeVerify) {
            // The link verifies one specific address; it is void once the address changed.
            if (!string.Equals(row.TokenEmail, row.UserEmail, StringComparison.OrdinalIgnoreCase))
                return new(EmailConfirmOutcome.InvalidToken);
            await conn.ExecuteAsync(new CommandDefinition("""
                UPDATE dbo.Users SET EmailConfirmed = 1, UpdatedAt = SYSUTCDATETIME() WHERE Id = @UserId;
                UPDATE dbo.EmailVerificationTokens SET ConsumedAtUtc = @Now
                WHERE UserId = @UserId AND Purpose = N'verify' AND ConsumedAtUtc IS NULL;
                """, new { row.UserId, Now = now }, tx, cancellationToken: cancellationToken));
            tx.Commit();

            if (!row.EmailConfirmed && DateTime.SpecifyKind(row.CreatedAt, DateTimeKind.Utc) > now - WelcomeWindow)
                await _notifier.NotifyWelcomeAsync(row.UserId);
            return new(EmailConfirmOutcome.Verified, row.UserId);
        }

        try {
            var taken = await conn.ExecuteScalarAsync<int>(new CommandDefinition(
                "SELECT COUNT(*) FROM dbo.Users WITH (UPDLOCK, HOLDLOCK) WHERE Email = @Email AND Id <> @UserId",
                new { Email = row.TokenEmail, row.UserId }, tx, cancellationToken: cancellationToken));
            if (taken > 0) {
                await ConsumeAllAsync(conn, tx, row.UserId, now, cancellationToken);
                tx.Commit();
                return new(EmailConfirmOutcome.EmailInUse);
            }
            await conn.ExecuteAsync(new CommandDefinition("""
                UPDATE dbo.Users
                SET Email = @NewEmail, EmailConfirmed = 1, SecurityStamp = NEWID(), UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @UserId;
                -- Reset links mailed to the previous address must not outlive the change.
                UPDATE dbo.PasswordResetTokens SET ConsumedAtUtc = @Now
                WHERE UserId = @UserId AND ConsumedAtUtc IS NULL;
                """, new { NewEmail = row.TokenEmail, row.UserId, Now = now }, tx, cancellationToken: cancellationToken));
            await ConsumeAllAsync(conn, tx, row.UserId, now, cancellationToken);
            tx.Commit();
        } catch (SqlException ex) when (ex.Number is 2601 or 2627) {
            // Someone registered the address between the check and the update.
            return new(EmailConfirmOutcome.EmailInUse);
        }

        _logger.LogInformation("Email address of user {UserId} changed through a verified link.", row.UserId);
        await _notifier.NotifyEmailChangedAsync(row.UserId, row.Id, row.UserEmail, row.TokenEmail, now);
        return new(EmailConfirmOutcome.Changed, row.UserId);
    }

    private static Task ConsumeAllAsync(IDbConnection conn, IDbTransaction tx, int userId, DateTime now, CancellationToken ct) =>
        conn.ExecuteAsync(new CommandDefinition("""
            UPDATE dbo.EmailVerificationTokens SET ConsumedAtUtc = @Now
            WHERE UserId = @UserId AND ConsumedAtUtc IS NULL
            """, new { UserId = userId, Now = now }, tx, cancellationToken: ct));

    private static Task<int> RecentCountAsync(IDbConnection conn, int userId, string purpose, DateTime now, CancellationToken ct) =>
        conn.ExecuteScalarAsync<int>(new CommandDefinition("""
            SELECT COUNT(*) FROM dbo.EmailVerificationTokens
            WHERE UserId = @UserId AND Purpose = @Purpose AND IssuedAtUtc > @Since
            """, new { UserId = userId, Purpose = purpose, Since = now - RequestWindow }, cancellationToken: ct));

    private static Task<long> InsertTokenAsync(IDbConnection conn, int userId, string purpose, string email, byte[] token,
        DateTime now, DateTime expiresAt, string? ipAddress, CancellationToken ct) =>
        conn.QuerySingleAsync<long>(new CommandDefinition("""
            INSERT INTO dbo.EmailVerificationTokens (UserId, Purpose, Email, TokenHash, IssuedAtUtc, ExpiresAtUtc, IssuedByIp)
            OUTPUT INSERTED.Id
            VALUES (@UserId, @Purpose, @Email, @TokenHash, @IssuedAt, @ExpiresAt, @Ip)
            """, new {
                UserId = userId, Purpose = purpose, Email = email, TokenHash = SHA256.HashData(token),
                IssuedAt = now, ExpiresAt = expiresAt,
                Ip = ipAddress is { Length: > 45 } ? ipAddress[..45] : ipAddress
            }, cancellationToken: ct));

    private string BuildUrl(byte[] token) =>
        $"{_emailOptions.CurrentValue.PublicBaseUrl.TrimEnd('/')}/verify-email?token={WebEncoders.Base64UrlEncode(token)}";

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

    private sealed class TokenRow {
        public long Id { get; set; }
        public int UserId { get; set; }
        public string Purpose { get; set; } = string.Empty;
        public string TokenEmail { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public bool EmailConfirmed { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
