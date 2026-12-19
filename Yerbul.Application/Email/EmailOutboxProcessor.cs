using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Yerbul.Domain.Email;

namespace Yerbul.Application.Email;

public sealed record EmailOutboxBatchResult(int Claimed, int Sent, int Retried, int Failed, int Cancelled, int Released,
    int ExpiredBeforeClaim, int ExhaustedLeases, int LeasesLost);

/// <summary>
/// Processes one batch of the outbox. Separated from the hosted service so
/// tests can drive it deterministically.
/// </summary>
public sealed class EmailOutboxProcessor {
    private readonly IEmailOutboxRepository _repository;
    private readonly IEmailTemplateRenderer _renderer;
    private readonly IEmailService _email;
    private readonly ISensitivePayloadProtector _protector;
    private readonly IOptionsMonitor<EmailOptions> _options;
    private readonly TimeProvider _time;
    private readonly ILogger<EmailOutboxProcessor> _logger;

    public EmailOutboxProcessor(IEmailOutboxRepository repository, IEmailTemplateRenderer renderer, IEmailService email,
        ISensitivePayloadProtector protector, IOptionsMonitor<EmailOptions> options, ILogger<EmailOutboxProcessor> logger,
        TimeProvider? time = null) {
        _repository = repository;
        _renderer = renderer;
        _email = email;
        _protector = protector;
        _options = options;
        _logger = logger;
        _time = time ?? TimeProvider.System;
    }

    public async Task<EmailOutboxBatchResult> ProcessBatchAsync(CancellationToken stoppingToken) {
        var options = _options.CurrentValue;
        var now = _time.GetUtcNow().UtcDateTime;
        var expired = await _repository.CancelExpiredAsync(now, stoppingToken);
        var exhausted = await _repository.FailExhaustedLeasesAsync(now, stoppingToken);
        if (expired > 0) _logger.LogInformation("Cancelled {Count} expired email(s) without sending.", expired);
        if (exhausted > 0) _logger.LogWarning("Marked {Count} email(s) failed after an abandoned final attempt.", exhausted);

        var lockId = Guid.NewGuid();
        var claimed = await _repository.ClaimBatchAsync(options.Outbox.BatchSize, lockId, now,
            now.AddSeconds(options.Outbox.LeaseSeconds), stoppingToken);

        int sent = 0, retried = 0, failed = 0, cancelled = 0, released = 0, lost = 0;
        for (var i = 0; i < claimed.Count; i++) {
            var message = claimed[i];
            if (stoppingToken.IsCancellationRequested) {
                // Shutdown before this message was touched: hand it back without using an attempt.
                for (var j = i; j < claimed.Count; j++)
                    if (await _repository.ReleaseAsync(claimed[j].Id, lockId, _time.GetUtcNow().UtcDateTime, CancellationToken.None)) released++;
                break;
            }
            var outcome = await ProcessOneAsync(message, lockId, options, stoppingToken);
            switch (outcome) {
                case Outcome.Sent: sent++; break;
                case Outcome.Retried: retried++; break;
                case Outcome.Failed: failed++; break;
                case Outcome.Cancelled: cancelled++; break;
                case Outcome.Released: released++; break;
                case Outcome.LeaseLost: lost++; break;
                case Outcome.Interrupted: break;
            }
            if (outcome == Outcome.Interrupted) {
                for (var j = i + 1; j < claimed.Count; j++)
                    if (await _repository.ReleaseAsync(claimed[j].Id, lockId, _time.GetUtcNow().UtcDateTime, CancellationToken.None)) released++;
                break;
            }
        }
        return new EmailOutboxBatchResult(claimed.Count, sent, retried, failed, cancelled, released, expired, exhausted, lost);
    }

    private enum Outcome { Sent, Retried, Failed, Cancelled, Released, LeaseLost, Interrupted }

    private async Task<Outcome> ProcessOneAsync(EmailOutboxMessage message, Guid lockId, EmailOptions options, CancellationToken stoppingToken) {
        var now = _time.GetUtcNow().UtcDateTime;
        if (message.ExpiresAtUtc is { } expires && expires <= now)
            return await Track(_repository.MarkCancelledAsync(message.Id, lockId, now, "Expired before delivery; not sent automatically.", CancellationToken.None), Outcome.Cancelled, message);

        EmailMessage email;
        try {
            if (!EmailTemplateCatalog.TryParse(message.TemplateKey, out var kind))
                throw new EmailTemplateException($"Unknown template key '{message.TemplateKey}'.");
            var parameters = JsonSerializer.Deserialize<Dictionary<string, string?>>(message.PayloadJson) ?? new();
            if (!string.IsNullOrEmpty(message.ProtectedPayload)) {
                if (!_protector.TryUnprotect(message.ProtectedPayload, out var json))
                    return await Track(_repository.MarkCancelledAsync(message.Id, lockId, now,
                        "Protected payload expired or unreadable; not sent automatically.", CancellationToken.None), Outcome.Cancelled, message);
                foreach (var (key, value) in JsonSerializer.Deserialize<Dictionary<string, string?>>(json) ?? new())
                    parameters[key] = value;
            }
            var rendered = _renderer.Render(kind, message.Language, parameters);
            email = new EmailMessage {
                MessageId = message.Id,
                ToAddress = message.RecipientAddress,
                ToName = message.RecipientName,
                Subject = rendered.Subject,
                HtmlBody = rendered.HtmlBody,
                TextBody = rendered.TextBody,
                Language = rendered.Language,
                TemplateKey = message.TemplateKey,
                InlineResources = rendered.InlineResources
            };
        }
        catch (Exception ex) when (ex is EmailTemplateException or JsonException) {
            _logger.LogError("Email {MessageId} ({Template}) cannot be rendered: {Error}", message.Id, message.TemplateKey, ex.Message);
            return await Track(_repository.MarkFailedAsync(message.Id, lockId, now, "Template rendering failed: " + ex.Message, CancellationToken.None), Outcome.Failed, message);
        }

        EmailSendResult result;
        try {
            result = await _email.SendAsync(email, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) {
            // SMTP may or may not have accepted the message. Leave it Processing: the
            // lease expires and the message is retried (at-least-once delivery).
            _logger.LogWarning("Email {MessageId} interrupted by shutdown during SMTP send; outcome unknown, lease will expire.", message.Id);
            return Outcome.Interrupted;
        }

        now = _time.GetUtcNow().UtcDateTime;
        switch (result.Status) {
            case EmailSendStatus.Accepted:
                return await Track(_repository.MarkSentAsync(message.Id, lockId, now, result.ProviderResponse, CancellationToken.None), Outcome.Sent, message);
            case EmailSendStatus.PermanentFailure:
                return await Track(_repository.MarkFailedAsync(message.Id, lockId, now, result.Error ?? "Permanent SMTP failure.", CancellationToken.None), Outcome.Failed, message);
            case EmailSendStatus.Disabled:
                // Never a success: hand the message back for when delivery is enabled again.
                return await Track(_repository.ReleaseAsync(message.Id, lockId, now.AddSeconds(options.Outbox.PollIntervalSeconds), CancellationToken.None), Outcome.Released, message);
            default:
                if (message.AttemptCount >= message.MaxAttempts) {
                    _logger.LogError("Email {MessageId} ({Template}) failed permanently after {Attempts} attempt(s).",
                        message.Id, message.TemplateKey, message.AttemptCount);
                    return await Track(_repository.MarkFailedAsync(message.Id, lockId, now,
                        $"Retry limit reached after {message.AttemptCount} attempt(s): {result.Error}", CancellationToken.None), Outcome.Failed, message);
                }
                var next = now + EmailRetryPolicy.DelayAfterAttempt(message.AttemptCount, options.RetryDelaySeconds, options.MaxRetryDelaySeconds);
                _logger.LogInformation("Email {MessageId} will be retried at {NextAttempt:o} (attempt {Attempt}/{Max}).",
                    message.Id, next, message.AttemptCount, message.MaxAttempts);
                return await Track(_repository.MarkRetryAsync(message.Id, lockId, next, result.Error ?? "Transient SMTP failure.", CancellationToken.None), Outcome.Retried, message);
        }
    }

    private async Task<Outcome> Track(Task<bool> update, Outcome outcome, EmailOutboxMessage message) {
        if (await update) return outcome;
        _logger.LogWarning("Email {MessageId}: processing lease was lost before the result could be stored.", message.Id);
        return Outcome.LeaseLost;
    }
}

/// <summary>Background worker that polls the outbox and runs retention cleanup.</summary>
public sealed class EmailOutboxWorker : BackgroundService {
    private readonly IServiceScopeFactory _scopes;
    private readonly IOptionsMonitor<EmailOptions> _options;
    private readonly TimeProvider _time;
    private readonly ILogger<EmailOutboxWorker> _logger;
    private DateTime _nextCleanupUtc = DateTime.MinValue;

    public EmailOutboxWorker(IServiceScopeFactory scopes, IOptionsMonitor<EmailOptions> options,
        ILogger<EmailOutboxWorker> logger, TimeProvider? time = null) {
        _scopes = scopes;
        _options = options;
        _logger = logger;
        _time = time ?? TimeProvider.System;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken) {
        _logger.LogInformation("Email outbox worker started (provider {Provider}).", _options.CurrentValue.Provider);
        var consecutiveErrors = 0;
        while (!stoppingToken.IsCancellationRequested) {
            var options = _options.CurrentValue;
            var delay = TimeSpan.FromSeconds(options.Outbox.PollIntervalSeconds);
            try {
                using var scope = _scopes.CreateScope();
                var processor = scope.ServiceProvider.GetRequiredService<EmailOutboxProcessor>();
                var result = await processor.ProcessBatchAsync(stoppingToken);
                if (result.Claimed > 0)
                    _logger.LogInformation("Email outbox batch: claimed {Claimed}, sent {Sent}, retried {Retried}, failed {Failed}, cancelled {Cancelled}, released {Released}.",
                        result.Claimed, result.Sent, result.Retried, result.Failed, result.Cancelled, result.Released);
                await CleanupIfDueAsync(scope.ServiceProvider, options, stoppingToken);
                consecutiveErrors = 0;
                // A full batch means more work may be waiting: continue immediately.
                if (result.Claimed >= options.Outbox.BatchSize && !stoppingToken.IsCancellationRequested) continue;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) {
                break;
            }
            catch (Exception ex) {
                consecutiveErrors++;
                // Database unavailable / migration missing: back off, never crash the host.
                _logger.LogError(ex, "Email outbox worker iteration failed ({Count} in a row).", consecutiveErrors);
                delay = TimeSpan.FromSeconds(Math.Min(options.Outbox.PollIntervalSeconds * Math.Pow(2, Math.Min(consecutiveErrors, 6)), 300));
            }
            try { await Task.Delay(delay, _time, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
        _logger.LogInformation("Email outbox worker stopped.");
    }

    private async Task CleanupIfDueAsync(IServiceProvider services, EmailOptions options, CancellationToken ct) {
        var now = _time.GetUtcNow().UtcDateTime;
        if (now < _nextCleanupUtc) return;
        _nextCleanupUtc = now.AddMinutes(options.Outbox.CleanupIntervalMinutes);
        var repository = services.GetRequiredService<IEmailOutboxRepository>();
        var cutoff = now.AddDays(-options.Outbox.RetentionDays);
        var total = 0;
        for (var i = 0; i < 20; i++) {
            var deleted = await repository.DeleteCompletedBeforeAsync(cutoff, 500, ct);
            total += deleted;
            if (deleted < 500) break;
        }
        if (total > 0) _logger.LogInformation("Email outbox retention removed {Count} finished message(s) older than {Days} days.", total, options.Outbox.RetentionDays);
    }
}

/// <summary>Startup validation hook: only enforces rules when delivery is enabled.</summary>
public sealed class EmailOptionsValidator : IValidateOptions<EmailOptions> {
    private readonly IHostEnvironment _environment;
    public EmailOptionsValidator(IHostEnvironment environment) => _environment = environment;

    public ValidateOptionsResult Validate(string? name, EmailOptions options) {
        var errors = EmailOptionsValidation.Validate(options, _environment.IsProduction()).ToList();
        if (options.IsDeliveryEnabled) {
            try { EmailTemplateRenderer.EnsureResourcesLoaded(); }
            catch (EmailTemplateException ex) { errors.Add("Email templates are incomplete: " + ex.Message); }
        }
        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
