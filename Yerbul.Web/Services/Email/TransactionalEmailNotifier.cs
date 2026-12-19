using System.Globalization;
using Dapper;
using Microsoft.Extensions.Options;
using Yerbul.Application.Email;
using Yerbul.Domain.Email;
using Yerbul.Infrastructure.Data;

namespace Yerbul.Web.Services.Email;

/// <summary>
/// Queues notification emails for events that already exist in the
/// application. Called only AFTER the business transaction committed and
/// never throws: an email problem can not undo or fail a registration, an
/// approval or a premium activation.
///
/// Authentication emails carry their token-bearing link as a sensitive,
/// expiring parameter (see docs/EMAIL_INFRASTRUCTURE.md §11).
/// </summary>
public sealed class TransactionalEmailNotifier {
    private readonly IEmailOutboxService _outbox;
    private readonly IDbConnectionFactory _db;
    private readonly IOptionsMonitor<EmailOptions> _options;
    private readonly ILogger<TransactionalEmailNotifier> _logger;

    public TransactionalEmailNotifier(IEmailOutboxService outbox, IDbConnectionFactory db,
        IOptionsMonitor<EmailOptions> options, ILogger<TransactionalEmailNotifier> logger) {
        _outbox = outbox;
        _db = db;
        _options = options;
        _logger = logger;
    }

    public Task NotifyWelcomeAsync(int userId) =>
        EnqueueForUserAsync(userId, EmailTemplateKind.WelcomeEmail, new(), $"welcome:user:{userId}");

    public Task NotifyBusinessRegistrationReceivedAsync(int ownerUserId) => SafeAsync(async () => {
        using var conn = _db.CreateConnection();
        var business = await conn.QuerySingleOrDefaultAsync<(int Id, string Name)>(
            "SELECT TOP (1) Id, Name FROM dbo.Businesses WHERE OwnerUserId = @UserId ORDER BY Id",
            new { UserId = ownerUserId });
        if (business.Id == 0) return;
        await EnqueueForUserAsync(ownerUserId, EmailTemplateKind.BusinessRegistrationReceived, new() {
            [EmailTemplateCatalog.BusinessName] = business.Name,
            [EmailTemplateCatalog.ApplicationDate] = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture)
        }, $"business-received:business:{business.Id}");
    }, "BusinessRegistrationReceived");

    public Task NotifyBusinessDecisionAsync(int businessId, string decision, string? reason) => SafeAsync(async () => {
        using var conn = _db.CreateConnection();
        var business = await conn.QuerySingleOrDefaultAsync<(string Name, int OwnerUserId)>(
            "SELECT Name, OwnerUserId FROM dbo.Businesses WHERE Id = @Id", new { Id = businessId });
        if (business.OwnerUserId == 0) return;
        if (decision == "approved")
            await EnqueueForUserAsync(business.OwnerUserId, EmailTemplateKind.BusinessApproved,
                new() { [EmailTemplateCatalog.BusinessName] = business.Name }, $"business-decision:{businessId}:approved");
        else if (decision == "rejected")
            await EnqueueForUserAsync(business.OwnerUserId, EmailTemplateKind.BusinessRejected, new() {
                [EmailTemplateCatalog.BusinessName] = business.Name,
                [EmailTemplateCatalog.RejectionReason] = reason?.Trim()
            }, $"business-decision:{businessId}:rejected");
    }, "BusinessDecision");

    public Task NotifyPremiumActivatedAsync(long premiumRequestId, int userId) => SafeAsync(async () => {
        using var conn = _db.CreateConnection();
        var expires = await conn.QuerySingleOrDefaultAsync<DateTime?>("""
            SELECT TOP (1) ExpiresAtUtc FROM dbo.UserPremiumSubscriptions
            WHERE UserId = @UserId AND Status = N'active' ORDER BY Id DESC
            """, new { UserId = userId });
        if (expires is null) return;
        await EnqueueForUserAsync(userId, EmailTemplateKind.PremiumActivated, new() {
            [EmailTemplateCatalog.SubscriptionEndDate] = DateTime.SpecifyKind(expires.Value, DateTimeKind.Utc).ToString("O", CultureInfo.InvariantCulture)
        }, $"premium-activated:request:{premiumRequestId}");
    }, "PremiumActivated");

    public Task NotifyPasswordResetAsync(int userId, long tokenId, string resetUrl, DateTime expiresAtUtc, int expiryMinutes) =>
        EnqueueForUserAsync(userId, EmailTemplateKind.PasswordReset, new() {
            [EmailTemplateCatalog.ExpirationMinutes] = expiryMinutes.ToString(CultureInfo.InvariantCulture)
        }, $"password-reset:token:{tokenId}",
        sensitive: new() { [EmailTemplateCatalog.ActionUrl] = resetUrl },
        expiresAtUtc: expiresAtUtc);

    public Task NotifyPasswordChangedAsync(int userId, DateTime changedAtUtc) =>
        EnqueueForUserAsync(userId, EmailTemplateKind.PasswordChanged, new() {
            [EmailTemplateCatalog.ChangedAt] = DateTime.SpecifyKind(changedAtUtc, DateTimeKind.Utc).ToString("O", CultureInfo.InvariantCulture)
        }, $"password-changed:user:{userId}:{changedAtUtc.Ticks}");

    public Task NotifyEmailVerificationAsync(int userId, long tokenId, string verifyUrl, DateTime expiresAtUtc, int expiryMinutes) =>
        EnqueueForUserAsync(userId, EmailTemplateKind.EmailVerification, new() {
            [EmailTemplateCatalog.ExpirationMinutes] = expiryMinutes.ToString(CultureInfo.InvariantCulture)
        }, $"email-verify:token:{tokenId}",
        sensitive: new() { [EmailTemplateCatalog.ActionUrl] = verifyUrl },
        expiresAtUtc: expiresAtUtc);

    /// <summary>Goes to the requested NEW address, which is not the account's address yet.</summary>
    public Task NotifyEmailChangeVerificationAsync(int userId, long tokenId, string newEmail, string confirmUrl,
        DateTime expiresAtUtc, int expiryMinutes) =>
        EnqueueForUserAsync(userId, EmailTemplateKind.EmailChangeVerification, new() {
            [EmailTemplateCatalog.NewEmail] = newEmail,
            [EmailTemplateCatalog.ExpirationMinutes] = expiryMinutes.ToString(CultureInfo.InvariantCulture)
        }, $"email-change:token:{tokenId}",
        sensitive: new() { [EmailTemplateCatalog.ActionUrl] = confirmUrl },
        expiresAtUtc: expiresAtUtc,
        recipientOverride: newEmail);

    /// <summary>Warns the PREVIOUS address after a verified change.</summary>
    public Task NotifyEmailChangedAsync(int userId, long tokenId, string previousEmail, string newEmail, DateTime changedAtUtc) =>
        EnqueueForUserAsync(userId, EmailTemplateKind.EmailChanged, new() {
            [EmailTemplateCatalog.NewEmail] = newEmail,
            [EmailTemplateCatalog.ChangedAt] = DateTime.SpecifyKind(changedAtUtc, DateTimeKind.Utc).ToString("O", CultureInfo.InvariantCulture)
        }, $"email-changed:token:{tokenId}",
        recipientOverride: previousEmail);

    private Task EnqueueForUserAsync(int userId, EmailTemplateKind template, Dictionary<string, string?> parameters, string idempotencyKey,
        Dictionary<string, string?>? sensitive = null, DateTime? expiresAtUtc = null, string? recipientOverride = null) =>
        SafeAsync(async () => {
            using var conn = _db.CreateConnection();
            var user = await conn.QuerySingleOrDefaultAsync<RecipientRow>("""
                SELECT u.Email, u.PreferredLang, u.IsActive, p.FullName
                FROM dbo.Users u LEFT JOIN dbo.Profiles p ON p.UserId = u.Id
                WHERE u.Id = @UserId
                """, new { UserId = userId });
            if (user is null || !user.IsActive) return;
            var name = string.IsNullOrWhiteSpace(user.FullName) || user.FullName.Contains('@') ? null : user.FullName.Trim();
            if (name is { Length: > 200 }) name = name[..200];
            parameters[EmailTemplateCatalog.CustomerName] = name;
            var result = await _outbox.EnqueueAsync(new EmailEnqueueRequest {
                Template = template,
                RecipientAddress = recipientOverride ?? user.Email,
                RecipientName = name,
                UserId = userId,
                Language = user.PreferredLang,
                Parameters = parameters,
                SensitiveParameters = sensitive ?? new Dictionary<string, string?>(),
                ExpiresAtUtc = expiresAtUtc,
                IdempotencyKey = idempotencyKey
            }, CancellationToken.None);
            if (result.Status == EmailEnqueueStatus.Rejected)
                _logger.LogWarning("Notification {Template} for user {UserId} was rejected: {Error}", template, userId, result.Error);
        }, template.ToString());

    private async Task SafeAsync(Func<Task> action, string what) {
        if (!_options.CurrentValue.IsDeliveryEnabled) return; // nothing to do, and no extra SQL
        try {
            await action();
        } catch (Exception ex) {
            _logger.LogError(ex, "Queuing the {Notification} email failed; the originating action is unaffected.", what);
        }
    }

    private sealed class RecipientRow {
        public string Email { get; set; } = string.Empty;
        public string? PreferredLang { get; set; }
        public bool IsActive { get; set; }
        public string? FullName { get; set; }
    }
}
