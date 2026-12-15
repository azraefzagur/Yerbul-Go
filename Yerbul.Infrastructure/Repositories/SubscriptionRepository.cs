using Dapper;
using Yerbul.Domain.Entities;
using Yerbul.Domain.Interfaces;
using Yerbul.Infrastructure.Data;

namespace Yerbul.Infrastructure.Repositories;

public sealed class SubscriptionRepository : ISubscriptionRepository
{
    private readonly IDbConnectionFactory _factory;

    public SubscriptionRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task<BusinessSubscriptionEntitlementSnapshot?> GetEntitlementSnapshotAsync(
        int businessId,
        DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        if (businessId <= 0) return null;
        if (nowUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("The entitlement timestamp must be UTC.", nameof(nowUtc));

        const string sql = """
            SELECT b.Id AS BusinessId,
                   b.IsActive AS BusinessIsActive,
                   b.IsApproved AS BusinessIsApproved,
                   s.Id AS BusinessSubscriptionId,
                   s.Status AS SubscriptionStatus,
                   s.StartsAtUtc,
                   s.ExpiresAtUtc,
                   s.CancelledAtUtc,
                   s.CancelAtPeriodEnd,
                   p.Code AS PlanCode,
                   p.IsActive AS PlanIsActive
            FROM dbo.Businesses AS b
            LEFT JOIN dbo.BusinessSubscriptions AS s
                ON s.BusinessId = b.Id
               AND s.Status IN (@ActiveStatus, @ScheduledStatus)
               AND s.StartsAtUtc <= @NowUtc AND @NowUtc < s.ExpiresAtUtc
               AND s.CancelledAtUtc IS NULL
            LEFT JOIN dbo.SubscriptionPlans AS p ON p.Id = s.PlanId
            WHERE b.Id = @BusinessId;
            """;

        using var connection = _factory.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<BusinessSubscriptionEntitlementSnapshot>(
            new CommandDefinition(sql, new
            {
                BusinessId = businessId,
                NowUtc = nowUtc,
                ActiveStatus = SubscriptionStatusCodes.Active,
                ScheduledStatus = SubscriptionStatusCodes.Scheduled
            }, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyCollection<int>> GetActivePlusBusinessIdsAsync(
        IReadOnlyCollection<int> businessIds, DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        if (businessIds.Count == 0) return Array.Empty<int>();
        if (nowUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("The entitlement timestamp must be UTC.", nameof(nowUtc));
        using var connection = _factory.CreateConnection();
        var ids = await connection.QueryAsync<int>(new CommandDefinition("""
            SELECT DISTINCT b.Id
            FROM dbo.Businesses b
            JOIN dbo.BusinessSubscriptions s ON s.BusinessId = b.Id
            JOIN dbo.SubscriptionPlans p ON p.Id = s.PlanId
            WHERE b.Id IN @BusinessIds AND b.IsActive = 1 AND b.IsApproved = 1
              AND p.Code = N'plus' AND p.IsActive = 1
              AND s.Status IN (N'active', N'scheduled') AND s.CancelledAtUtc IS NULL
              AND s.StartsAtUtc <= @NowUtc AND @NowUtc < s.ExpiresAtUtc
            """, new { BusinessIds = businessIds, NowUtc = nowUtc }, cancellationToken: cancellationToken));
        return ids.ToArray();
    }
}
