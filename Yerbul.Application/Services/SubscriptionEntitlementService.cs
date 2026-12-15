using Yerbul.Domain.Entities;
using Yerbul.Domain.Interfaces;

namespace Yerbul.Application.Services;

/// <summary>
/// Evaluates Plus from server-side subscription state only. Legacy Businesses.SubscriptionPlan
/// and client-supplied flags are intentionally excluded.
/// </summary>
public sealed class SubscriptionEntitlementService
{
    private readonly ISubscriptionRepository _repository;
    private readonly TimeProvider _clock;

    public SubscriptionEntitlementService(ISubscriptionRepository repository, TimeProvider? clock = null)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _clock = clock ?? TimeProvider.System;
    }

    public async Task<bool> HasPlusAsync(int businessId, CancellationToken cancellationToken = default)
    {
        if (businessId <= 0) return false;
        var nowUtc = _clock.GetUtcNow().UtcDateTime;
        var state = await _repository.GetEntitlementSnapshotAsync(businessId, nowUtc, cancellationToken);
        return IsPlusActive(state, _clock.GetUtcNow().UtcDateTime);
    }

    public Task<IReadOnlyCollection<int>> GetActivePlusBusinessIdsAsync(
        IReadOnlyCollection<int> businessIds, CancellationToken cancellationToken = default) =>
        _repository.GetActivePlusBusinessIdsAsync(businessIds, _clock.GetUtcNow().UtcDateTime, cancellationToken);

    internal static bool IsPlusActive(BusinessSubscriptionEntitlementSnapshot? state, DateTime nowUtc)
    {
        if (state is null || !state.BusinessIsActive || !state.BusinessIsApproved ||
            state.BusinessSubscriptionId is null ||
            (state.SubscriptionStatus != SubscriptionStatusCodes.Active &&
             state.SubscriptionStatus != SubscriptionStatusCodes.Scheduled) ||
            !string.Equals(state.PlanCode, SubscriptionPlanCodes.Plus, StringComparison.Ordinal) ||
            state.PlanIsActive != true || state.CancelledAtUtc is not null ||
            state.StartsAtUtc is null || state.ExpiresAtUtc is null ||
            nowUtc.Kind != DateTimeKind.Utc ||
            state.StartsAtUtc.Value.Kind == DateTimeKind.Local ||
            state.ExpiresAtUtc.Value.Kind == DateTimeKind.Local)
        {
            return false;
        }

        // SQL datetime2 is returned with Kind=Unspecified; the *Utc columns are UTC by contract.
        var startsUtc = DateTime.SpecifyKind(state.StartsAtUtc.Value, DateTimeKind.Utc);
        var expiresUtc = DateTime.SpecifyKind(state.ExpiresAtUtc.Value, DateTimeKind.Utc);
        return startsUtc < expiresUtc && startsUtc <= nowUtc && nowUtc < expiresUtc;
    }
}
