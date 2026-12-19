namespace Yerbul.Domain.Email;

/// <summary>The 12 transactional templates. Names are stored in the outbox; do not rename.</summary>
public enum EmailTemplateKind {
    WelcomeEmail,
    EmailVerification,
    PasswordReset,
    PasswordChanged,
    EmailChangeVerification,
    BusinessRegistrationReceived,
    BusinessApproved,
    BusinessRejected,
    BusinessSuspended,
    PremiumActivated,
    PremiumExpiring,
    PremiumExpired,
    /// <summary>Sent to the OLD address after a verified email change.</summary>
    EmailChanged
}

public sealed record EmailInlineResource(string ContentId, string FileName, string MediaType, byte[] Content);

/// <summary>A fully rendered message ready for SMTP.</summary>
public sealed class EmailMessage {
    /// <summary>Stable id; becomes the Message-ID header so retries carry the same id.</summary>
    public Guid MessageId { get; init; } = Guid.NewGuid();
    public required string ToAddress { get; init; }
    public string? ToName { get; init; }
    public required string Subject { get; init; }
    public required string HtmlBody { get; init; }
    public required string TextBody { get; init; }
    public string Language { get; init; } = "tr";
    public string? TemplateKey { get; init; }
    public IReadOnlyList<EmailInlineResource> InlineResources { get; init; } = Array.Empty<EmailInlineResource>();
}

public enum EmailSendStatus {
    /// <summary>The SMTP server accepted the message. This is NOT proof of inbox delivery.</summary>
    Accepted,
    /// <summary>Delivery is disabled by configuration. Never a success.</summary>
    Disabled,
    /// <summary>Temporary problem (connection, timeout, 4xx). Retry later.</summary>
    TransientFailure,
    /// <summary>Will not succeed by retrying (invalid recipient, 5xx rejection).</summary>
    PermanentFailure
}

public sealed record EmailSendResult(EmailSendStatus Status, string? ProviderResponse = null, string? Error = null) {
    public bool IsAccepted => Status == EmailSendStatus.Accepted;
    public static EmailSendResult Accepted(string? providerResponse) => new(EmailSendStatus.Accepted, providerResponse);
    public static EmailSendResult Disabled() => new(EmailSendStatus.Disabled, Error: "Email delivery is disabled.");
    public static EmailSendResult Transient(string error) => new(EmailSendStatus.TransientFailure, Error: error);
    public static EmailSendResult Permanent(string error) => new(EmailSendStatus.PermanentFailure, Error: error);
}

public interface IEmailService {
    /// <summary>Sends one message. Returns a classified result; throws only on caller cancellation.</summary>
    Task<EmailSendResult> SendAsync(EmailMessage message, CancellationToken cancellationToken);
}

public sealed class RenderedEmail {
    public required string Subject { get; init; }
    public required string HtmlBody { get; init; }
    public required string TextBody { get; init; }
    public required string Language { get; init; }
    public IReadOnlyList<EmailInlineResource> InlineResources { get; init; } = Array.Empty<EmailInlineResource>();
}

public interface IEmailTemplateRenderer {
    /// <summary>Renders a template. Throws <see cref="EmailTemplateException"/> on missing or invalid data.</summary>
    RenderedEmail Render(EmailTemplateKind template, string? language, IReadOnlyDictionary<string, string?> parameters);
}

public sealed class EmailTemplateException : Exception {
    public EmailTemplateException(string message) : base(message) { }
}

public sealed class EmailEnqueueRequest {
    public required EmailTemplateKind Template { get; init; }
    public required string RecipientAddress { get; init; }
    public string? RecipientName { get; init; }
    public int? UserId { get; init; }
    public string? Language { get; init; }
    /// <summary>Non-sensitive template parameters. Stored as plain JSON.</summary>
    public IReadOnlyDictionary<string, string?> Parameters { get; init; } = new Dictionary<string, string?>();
    /// <summary>Sensitive parameters (action URLs with tokens). Encrypted and time-limited.</summary>
    public IReadOnlyDictionary<string, string?> SensitiveParameters { get; init; } = new Dictionary<string, string?>();
    /// <summary>Optional caller key that prevents enqueueing the same notification twice.</summary>
    public string? IdempotencyKey { get; init; }
    /// <summary>After this instant the message is cancelled instead of delivered.</summary>
    public DateTime? ExpiresAtUtc { get; init; }
}

public enum EmailEnqueueStatus { Enqueued, Duplicate, Disabled, Rejected }

public sealed record EmailEnqueueResult(EmailEnqueueStatus Status, Guid? MessageId = null, string? Error = null) {
    public static EmailEnqueueResult Disabled() => new(EmailEnqueueStatus.Disabled, Error: "Email delivery is disabled; nothing was queued.");
    public static EmailEnqueueResult Rejected(string error) => new(EmailEnqueueStatus.Rejected, Error: error);
}

public interface IEmailOutboxService {
    Task<EmailEnqueueResult> EnqueueAsync(EmailEnqueueRequest request, CancellationToken cancellationToken);
}

/// <summary>Encrypts sensitive outbox parameters with a built-in expiry.</summary>
public interface ISensitivePayloadProtector {
    string Protect(string plaintext, DateTimeOffset expiresAt);
    /// <summary>False when the value is expired, tampered with, or the key is gone.</summary>
    bool TryUnprotect(string protectedValue, out string plaintext);
}
