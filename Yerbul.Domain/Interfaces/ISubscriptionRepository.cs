using Yerbul.Domain.Entities;

namespace Yerbul.Domain.Interfaces;

// Read models for subscription entitlements. Mutations are restricted to the admin workflow.
public interface ISubscriptionRepository
{
    Task<BusinessSubscriptionEntitlementSnapshot?> GetEntitlementSnapshotAsync(
        int businessId,
        DateTime nowUtc,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<int>> GetActivePlusBusinessIdsAsync(
        IReadOnlyCollection<int> businessIds, DateTime nowUtc,
        CancellationToken cancellationToken = default);
}
