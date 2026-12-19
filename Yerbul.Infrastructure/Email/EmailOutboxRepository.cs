using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using Yerbul.Domain.Email;
using Yerbul.Infrastructure.Data;

namespace Yerbul.Infrastructure.Email;

/// <summary>
/// Dapper access to dbo.EmailOutbox (migration 023).
///
/// Concurrency model:
///  * Claiming uses UPDLOCK + READPAST + ROWLOCK inside a single UPDATE, so two
///    workers never receive the same row and never block on each other.
///  * Every state change after a claim is fenced by the LockId issued at claim
///    time. A worker whose lease expired and was re-claimed by another worker
///    updates zero rows instead of overwriting newer state.
///  * Delivery is at-least-once: if a worker crashes after SMTP accepted the
///    message but before MarkSent, the lease expires and the message is retried.
///  * READPAST statements first set READ COMMITTED. Pooled connections keep
///    the isolation level of their last transaction, and registration uses
///    SERIALIZABLE; READPAST is invalid there and the worker would stall.
///
/// All timestamps are UTC and are sent as DATETIME2 explicitly. Dapper's
/// default DATETIME mapping rounds to 3.33 ms, which can push a just-enqueued
/// NextAttemptAtUtc past the claim time and silently skip the row.
/// </summary>
public sealed class EmailOutboxRepository : IEmailOutboxRepository {
    private const string Columns = @"Id, IdempotencyKey, UserId, RecipientAddress, RecipientName, TemplateKey, Language,
        PayloadJson, ProtectedPayload, Status, AttemptCount, MaxAttempts, CreatedAtUtc, NextAttemptAtUtc, ExpiresAtUtc,
        LockId, LockedUntilUtc, LastAttemptAtUtc, SentAtUtc, CompletedAtUtc, ProviderMessageId, LastError";

    private readonly IDbConnectionFactory _factory;
    public EmailOutboxRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task<(bool Inserted, Guid Id)> InsertAsync(EmailOutboxMessage m, CancellationToken ct) {
        using var conn = _factory.CreateConnection();
        const string sql = @"
INSERT INTO dbo.EmailOutbox (Id, IdempotencyKey, UserId, RecipientAddress, RecipientName, TemplateKey, Language,
    PayloadJson, ProtectedPayload, Status, AttemptCount, MaxAttempts, CreatedAtUtc, NextAttemptAtUtc, ExpiresAtUtc)
SELECT @Id, @IdempotencyKey, @UserId, @RecipientAddress, @RecipientName, @TemplateKey, @Language,
    @PayloadJson, @ProtectedPayload, N'Pending', 0, @MaxAttempts, @CreatedAtUtc, @NextAttemptAtUtc, @ExpiresAtUtc
WHERE @IdempotencyKey IS NULL OR NOT EXISTS (
    SELECT 1 FROM dbo.EmailOutbox WITH (UPDLOCK, HOLDLOCK) WHERE IdempotencyKey = @IdempotencyKey);
SELECT @@ROWCOUNT;";
        var p = new DynamicParameters();
        p.Add("Id", m.Id, DbType.Guid);
        p.Add("IdempotencyKey", m.IdempotencyKey, DbType.String, size: 200);
        p.Add("UserId", m.UserId, DbType.Int32);
        p.Add("RecipientAddress", m.RecipientAddress, DbType.String, size: 320);
        p.Add("RecipientName", m.RecipientName, DbType.String, size: 200);
        p.Add("TemplateKey", m.TemplateKey, DbType.String, size: 64);
        p.Add("Language", m.Language, DbType.String, size: 5);
        p.Add("PayloadJson", m.PayloadJson, DbType.String, size: -1);
        p.Add("ProtectedPayload", m.ProtectedPayload, DbType.String, size: -1);
        p.Add("MaxAttempts", m.MaxAttempts, DbType.Int32);
        p.Add("CreatedAtUtc", m.CreatedAtUtc, DbType.DateTime2);
        p.Add("NextAttemptAtUtc", m.NextAttemptAtUtc, DbType.DateTime2);
        p.Add("ExpiresAtUtc", m.ExpiresAtUtc, DbType.DateTime2);
        try {
            var inserted = await conn.ExecuteScalarAsync<int>(new CommandDefinition(sql, p, cancellationToken: ct));
            if (inserted == 1) return (true, m.Id);
        } catch (SqlException ex) when (ex.Number is 2601 or 2627 && m.IdempotencyKey is not null) {
            // A concurrent insert with the same key won the race.
        }
        var existing = await conn.ExecuteScalarAsync<Guid>(new CommandDefinition(
            "SELECT Id FROM dbo.EmailOutbox WHERE IdempotencyKey = @Key", new { Key = m.IdempotencyKey }, cancellationToken: ct));
        return (false, existing);
    }

    public async Task<EmailOutboxMessage?> GetAsync(Guid id, CancellationToken ct) {
        using var conn = _factory.CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<EmailOutboxMessage>(new CommandDefinition(
            $"SELECT {Columns} FROM dbo.EmailOutbox WHERE Id = @Id", new { Id = id }, cancellationToken: ct));
    }

    public async Task<int> CancelExpiredAsync(DateTime nowUtc, CancellationToken ct) {
        using var conn = _factory.CreateConnection();
        const string sql = @"
SET TRANSACTION ISOLATION LEVEL READ COMMITTED;
UPDATE dbo.EmailOutbox WITH (READPAST, ROWLOCK)
SET Status = N'Cancelled', LockId = NULL, LockedUntilUtc = NULL, CompletedAtUtc = @Now,
    LastError = N'Expired before delivery; not sent automatically.'
WHERE ExpiresAtUtc IS NOT NULL AND ExpiresAtUtc <= @Now
  AND (Status = N'Pending' OR (Status = N'Processing' AND LockedUntilUtc < @Now));";
        return await conn.ExecuteAsync(new CommandDefinition(sql, Times(("Now", nowUtc)), cancellationToken: ct));
    }

    public async Task<int> FailExhaustedLeasesAsync(DateTime nowUtc, CancellationToken ct) {
        using var conn = _factory.CreateConnection();
        const string sql = @"
SET TRANSACTION ISOLATION LEVEL READ COMMITTED;
UPDATE dbo.EmailOutbox WITH (READPAST, ROWLOCK)
SET Status = N'Failed', LockId = NULL, LockedUntilUtc = NULL, CompletedAtUtc = @Now,
    LastError = N'Processing lease expired after the final attempt; SMTP outcome unknown.'
WHERE Status = N'Processing' AND LockedUntilUtc < @Now AND AttemptCount >= MaxAttempts;";
        return await conn.ExecuteAsync(new CommandDefinition(sql, Times(("Now", nowUtc)), cancellationToken: ct));
    }

    public async Task<IReadOnlyList<EmailOutboxMessage>> ClaimBatchAsync(int batchSize, Guid lockId, DateTime nowUtc,
        DateTime leaseUntilUtc, CancellationToken ct) {
        using var conn = _factory.CreateConnection();
        var sql = $@"
SET TRANSACTION ISOLATION LEVEL READ COMMITTED;
;WITH due AS (
    SELECT TOP (@BatchSize) *
    FROM dbo.EmailOutbox WITH (UPDLOCK, READPAST, ROWLOCK)
    WHERE ((Status = N'Pending' AND NextAttemptAtUtc <= @Now)
        OR (Status = N'Processing' AND LockedUntilUtc < @Now AND AttemptCount < MaxAttempts))
      AND (ExpiresAtUtc IS NULL OR ExpiresAtUtc > @Now)
    ORDER BY NextAttemptAtUtc, Sequence)
UPDATE due
SET Status = N'Processing', LockId = @LockId, LockedUntilUtc = @LeaseUntil,
    AttemptCount = AttemptCount + 1, LastAttemptAtUtc = @Now
OUTPUT {string.Join(", ", Columns.Split(',').Select(c => "inserted." + c.Trim()))};";
        var p = Times(("Now", nowUtc), ("LeaseUntil", leaseUntilUtc));
        p.Add("BatchSize", batchSize, DbType.Int32);
        p.Add("LockId", lockId, DbType.Guid);
        var rows = await conn.QueryAsync<EmailOutboxMessage>(new CommandDefinition(sql, p, cancellationToken: ct));
        return rows.ToList();
    }

    public Task<bool> MarkSentAsync(Guid id, Guid lockId, DateTime nowUtc, string? providerMessageId, CancellationToken ct) =>
        FencedUpdateAsync(@"Status = N'Sent', SentAtUtc = @Now, CompletedAtUtc = @Now, ProviderMessageId = @Value, LastError = NULL",
            id, lockId, nowUtc, providerMessageId, ct);

    public Task<bool> MarkRetryAsync(Guid id, Guid lockId, DateTime nextAttemptUtc, string error, CancellationToken ct) =>
        FencedUpdateAsync("Status = N'Pending', NextAttemptAtUtc = @Now, LastError = @Value", id, lockId, nextAttemptUtc, Clip(error), ct);

    public Task<bool> MarkFailedAsync(Guid id, Guid lockId, DateTime nowUtc, string error, CancellationToken ct) =>
        FencedUpdateAsync("Status = N'Failed', CompletedAtUtc = @Now, LastError = @Value", id, lockId, nowUtc, Clip(error), ct);

    public Task<bool> MarkCancelledAsync(Guid id, Guid lockId, DateTime nowUtc, string reason, CancellationToken ct) =>
        FencedUpdateAsync("Status = N'Cancelled', CompletedAtUtc = @Now, LastError = @Value", id, lockId, nowUtc, Clip(reason), ct);

    /// <summary>Back to Pending, attempt refunded; <paramref name="nowUtc"/> becomes the next attempt time.</summary>
    public Task<bool> ReleaseAsync(Guid id, Guid lockId, DateTime nowUtc, CancellationToken ct) =>
        FencedUpdateAsync("Status = N'Pending', AttemptCount = CASE WHEN AttemptCount > 0 THEN AttemptCount - 1 ELSE 0 END, NextAttemptAtUtc = @Now",
            id, lockId, nowUtc, null, ct);

    public async Task<int> DeleteCompletedBeforeAsync(DateTime cutoffUtc, int batchSize, CancellationToken ct) {
        using var conn = _factory.CreateConnection();
        const string sql = @"
DELETE TOP (@BatchSize) FROM dbo.EmailOutbox
WHERE CompletedAtUtc IS NOT NULL AND CompletedAtUtc < @Cutoff
  AND Status IN (N'Sent', N'Failed', N'Cancelled');";
        var p = Times(("Cutoff", cutoffUtc));
        p.Add("BatchSize", batchSize, DbType.Int32);
        return await conn.ExecuteAsync(new CommandDefinition(sql, p, cancellationToken: ct));
    }

    private async Task<bool> FencedUpdateAsync(string set, Guid id, Guid lockId, DateTime nowUtc, string? value, CancellationToken ct) {
        using var conn = _factory.CreateConnection();
        var sql = $@"UPDATE dbo.EmailOutbox SET {set}, LockId = NULL, LockedUntilUtc = NULL
WHERE Id = @Id AND LockId = @LockId AND Status = N'Processing';";
        var p = Times(("Now", nowUtc));
        p.Add("Id", id, DbType.Guid);
        p.Add("LockId", lockId, DbType.Guid);
        p.Add("Value", value, DbType.String, size: 1000);
        return await conn.ExecuteAsync(new CommandDefinition(sql, p, cancellationToken: ct)) == 1;
    }

    private static DynamicParameters Times(params (string Name, DateTime Value)[] values) {
        var p = new DynamicParameters();
        foreach (var (name, value) in values) p.Add(name, value, DbType.DateTime2);
        return p;
    }

    private static string Clip(string value) => value.Length <= 1000 ? value : value[..1000];
}
