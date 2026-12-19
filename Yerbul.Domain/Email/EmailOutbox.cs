namespace Yerbul.Domain.Email;

public static class EmailOutboxStatus {
    public const string Pending = "Pending";
    public const string Processing = "Processing";
    public const string Sent = "Sent";
    public const string Failed = "Failed";
    public const string Cancelled = "Cancelled";
}

/// <summary>One row of dbo.EmailOutbox.</summary>
public sealed class EmailOutboxMessage {
    public Guid Id { get; set; }
    public string? IdempotencyKey { get; set; }
    public int? UserId { get; set; }
    public string RecipientAddress { get; set; } = string.Empty;
    public string? RecipientName { get; set; }
    public string TemplateKey { get; set; } = string.Empty;
    public string Language { get; set; } = "tr";
    public string PayloadJson { get; set; } = "{}";
    public string? ProtectedPayload { get; set; }
    public string Status { get; set; } = EmailOutboxStatus.Pending;
    public int AttemptCount { get; set; }
    public int MaxAttempts { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime NextAttemptAtUtc { get; set; }
    public DateTime? ExpiresAtUtc { get; set; }
    public Guid? LockId { get; set; }
    public DateTime? LockedUntilUtc { get; set; }
    public DateTime? LastAttemptAtUtc { get; set; }
    public DateTime? SentAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public string? ProviderMessageId { get; set; }
    public string? LastError { get; set; }
}

public interface IEmailOutboxRepository {
    /// <summary>Inserts the message unless its idempotency key exists. Returns the stored id and whether it was new.</summary>
    Task<(bool Inserted, Guid Id)> InsertAsync(EmailOutboxMessage message, CancellationToken cancellationToken);
    Task<EmailOutboxMessage?> GetAsync(Guid id, CancellationToken cancellationToken);
    /// <summary>Cancels pending messages (and expired leases) whose ExpiresAtUtc passed.</summary>
    Task<int> CancelExpiredAsync(DateTime nowUtc, CancellationToken cancellationToken);
    /// <summary>Marks abandoned leases that already used their final attempt as Failed.</summary>
    Task<int> FailExhaustedLeasesAsync(DateTime nowUtc, CancellationToken cancellationToken);
    /// <summary>Atomically claims due messages for one worker (UPDLOCK + READPAST).</summary>
    Task<IReadOnlyList<EmailOutboxMessage>> ClaimBatchAsync(int batchSize, Guid lockId, DateTime nowUtc, DateTime leaseUntilUtc, CancellationToken cancellationToken);
    Task<bool> MarkSentAsync(Guid id, Guid lockId, DateTime nowUtc, string? providerMessageId, CancellationToken cancellationToken);
    Task<bool> MarkRetryAsync(Guid id, Guid lockId, DateTime nextAttemptUtc, string error, CancellationToken cancellationToken);
    Task<bool> MarkFailedAsync(Guid id, Guid lockId, DateTime nowUtc, string error, CancellationToken cancellationToken);
    Task<bool> MarkCancelledAsync(Guid id, Guid lockId, DateTime nowUtc, string reason, CancellationToken cancellationToken);
    /// <summary>Returns a claimed but untouched message to Pending without consuming an attempt.</summary>
    Task<bool> ReleaseAsync(Guid id, Guid lockId, DateTime nowUtc, CancellationToken cancellationToken);
    Task<int> DeleteCompletedBeforeAsync(DateTime cutoffUtc, int batchSize, CancellationToken cancellationToken);
}
