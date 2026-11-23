using Yerbul.Domain.Entities;

namespace Yerbul.Domain.Interfaces;

// Read only in this phase. Subscription mutations require a future admin-only workflow.
public interface ISubscriptionRepository
{
    Task<BusinessSubscriptionEntitlementSnapshot?> GetEntitlementSnapshotAsync(
        int businessId,
        DateTime nowUtc,
        CancellationToken cancellationToken = default);
}
