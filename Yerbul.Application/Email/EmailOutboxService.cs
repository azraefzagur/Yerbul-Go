using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Yerbul.Domain.Email;

namespace Yerbul.Application.Email;

/// <summary>
/// Validates and stores transactional emails in dbo.EmailOutbox. Never talks
/// to SMTP, so web requests never wait for a mail server.
/// </summary>
public sealed class EmailOutboxService : IEmailOutboxService {
    private readonly IEmailOutboxRepository _repository;
    private readonly ISensitivePayloadProtector _protector;
    private readonly IOptionsMonitor<EmailOptions> _options;
    private readonly TimeProvider _time;
    private readonly ILogger<EmailOutboxService> _logger;

    public EmailOutboxService(IEmailOutboxRepository repository, ISensitivePayloadProtector protector,
        IOptionsMonitor<EmailOptions> options, ILogger<EmailOutboxService> logger, TimeProvider? time = null) {
        _repository = repository;
        _protector = protector;
        _options = options;
        _logger = logger;
        _time = time ?? TimeProvider.System;
    }

    public async Task<EmailEnqueueResult> EnqueueAsync(EmailEnqueueRequest request, CancellationToken cancellationToken) {
        var options = _options.CurrentValue;
        if (!options.IsDeliveryEnabled) {
            _logger.LogDebug("Email {Template} not queued: delivery disabled.", request.Template);
            return EmailEnqueueResult.Disabled();
        }

        var error = Validate(request, options, out var definition);
        if (error is not null) {
            _logger.LogWarning("Email {Template} for {Recipient} rejected: {Error}",
                request.Template, EmailAddressRules.Mask(request.RecipientAddress), error);
            return EmailEnqueueResult.Rejected(error);
        }

        var now = _time.GetUtcNow().UtcDateTime;
        string? protectedPayload = null;
        if (request.SensitiveParameters.Count > 0) {
            var json = JsonSerializer.Serialize(request.SensitiveParameters);
            protectedPayload = _protector.Protect(json, new DateTimeOffset(DateTime.SpecifyKind(request.ExpiresAtUtc!.Value, DateTimeKind.Utc)));
        }

        var message = new EmailOutboxMessage {
            Id = Guid.NewGuid(),
            IdempotencyKey = string.IsNullOrWhiteSpace(request.IdempotencyKey) ? null : request.IdempotencyKey.Trim(),
            UserId = request.UserId,
            RecipientAddress = request.RecipientAddress.Trim(),
            RecipientName = string.IsNullOrWhiteSpace(request.RecipientName) ? null : request.RecipientName.Trim(),
            TemplateKey = definition!.Kind.ToString(),
            Language = EmailTemplateCatalog.NormalizeLanguage(request.Language, options.DefaultLanguage),
            PayloadJson = JsonSerializer.Serialize(request.Parameters),
            ProtectedPayload = protectedPayload,
            MaxAttempts = options.MaxAttempts,
            CreatedAtUtc = now,
            NextAttemptAtUtc = now,
            ExpiresAtUtc = request.ExpiresAtUtc is { } e ? DateTime.SpecifyKind(e, DateTimeKind.Utc) : null
        };

        try {
            var (inserted, id) = await _repository.InsertAsync(message, cancellationToken);
            if (!inserted) {
                _logger.LogInformation("Email {Template} already queued as {MessageId} (idempotency key).", request.Template, id);
                return new EmailEnqueueResult(EmailEnqueueStatus.Duplicate, id);
            }
            _logger.LogInformation("Email {MessageId} ({Template}, {Language}) queued for {Recipient}.",
                id, request.Template, message.Language, EmailAddressRules.Mask(message.RecipientAddress));
            return new EmailEnqueueResult(EmailEnqueueStatus.Enqueued, id);
        }
        catch (SqlException ex) when (ex.Number == 208) {
            throw new InvalidOperationException(
                "dbo.EmailOutbox does not exist. Apply database/023_create_email_outbox.sql before enabling email delivery.", ex);
        }
    }

    internal string? Validate(EmailEnqueueRequest request, EmailOptions options, out EmailTemplateDefinition? definition) {
        definition = null;
        try { definition = EmailTemplateCatalog.Get(request.Template); }
        catch (EmailTemplateException ex) { return ex.Message; }

        if (!EmailAddressRules.IsValid(request.RecipientAddress?.Trim()))
            return "Invalid recipient address format.";
        if (request.RecipientName is { Length: > 200 } || request.RecipientName?.Any(char.IsControl) == true)
            return "Recipient name is too long or contains control characters.";
        if (request.IdempotencyKey is { Length: > 200 })
            return "Idempotency key exceeds 200 characters.";

        var allowed = definition.AllParameters.ToHashSet(StringComparer.Ordinal);
        var sensitive = definition.Sensitive.ToHashSet(StringComparer.Ordinal);
        foreach (var key in request.Parameters.Keys) {
            if (sensitive.Contains(key))
                return $"Variable '{key}' is sensitive and must be passed in SensitiveParameters, never in plain parameters.";
            if (!allowed.Contains(key)) return $"Template '{definition.Kind}' does not accept variable '{key}'.";
        }
        foreach (var key in request.SensitiveParameters.Keys)
            if (!sensitive.Contains(key)) return $"Variable '{key}' is not a sensitive variable of '{definition.Kind}'.";

        var now = _time.GetUtcNow().UtcDateTime;
        if (request.ExpiresAtUtc is { } expires) {
            if (expires.Kind == DateTimeKind.Local) return "ExpiresAtUtc must be a UTC value.";
            if (expires <= now) return "ExpiresAtUtc is already in the past.";
        }
        if (definition.RequiresExpiry) {
            if (request.ExpiresAtUtc is null) return $"Template '{definition.Kind}' requires ExpiresAtUtc.";
            if (request.ExpiresAtUtc.Value > now.AddMinutes(options.Outbox.MaxSensitiveLifetimeMinutes))
                return $"ExpiresAtUtc exceeds Email:Outbox:MaxSensitiveLifetimeMinutes ({options.Outbox.MaxSensitiveLifetimeMinutes}).";
            foreach (var key in definition.Sensitive)
                if (!request.SensitiveParameters.TryGetValue(key, out var v) || string.IsNullOrWhiteSpace(v))
                    return $"Template '{definition.Kind}' requires sensitive variable '{key}'.";
        }

        var missing = definition.Required.Where(r => !sensitive.Contains(r) &&
            (!request.Parameters.TryGetValue(r, out var v) || string.IsNullOrWhiteSpace(v))).ToList();
        if (missing.Count > 0) return $"Missing required variable(s): {string.Join(", ", missing)}.";
        return null;
    }
}

/// <summary>Exponential backoff: base x 2^(attempt-1), capped.</summary>
public static class EmailRetryPolicy {
    public static TimeSpan DelayAfterAttempt(int attempt, int baseDelaySeconds, int maxDelaySeconds) {
        if (attempt < 1) attempt = 1;
        var exponent = Math.Min(attempt - 1, 20);
        var seconds = Math.Min((double)baseDelaySeconds * Math.Pow(2, exponent), maxDelaySeconds);
        return TimeSpan.FromSeconds(seconds);
    }
}
