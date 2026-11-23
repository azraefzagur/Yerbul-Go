namespace Yerbul.Domain.Entities;

// SQL datetime2 values in these models are UTC by contract.
public sealed class SubscriptionPlan
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public sealed class BusinessSubscription
{
    public long Id { get; set; }
    public int BusinessId { get; set; }
    public int PlanId { get; set; }
    public long? RenewalOfSubscriptionId { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime StartsAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public bool CancelAtPeriodEnd { get; set; }
    public string? PaymentProvider { get; set; }
    public string? ExternalSubscriptionId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public sealed class SubscriptionAudit
{
    public long Id { get; set; }
    public long BusinessSubscriptionId { get; set; }
    public string Action { get; set; } = string.Empty;
    public int? PerformedByUserId { get; set; }
    public string? Reason { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

// Minimal read model for entitlement; no owner or payment details leave the repository.
public sealed class BusinessSubscriptionEntitlementSnapshot
{
    public int BusinessId { get; set; }
    public bool BusinessIsActive { get; set; }
    public bool BusinessIsApproved { get; set; }
    public long? BusinessSubscriptionId { get; set; }
    public string? SubscriptionStatus { get; set; }
    public DateTime? StartsAtUtc { get; set; }
    public DateTime? ExpiresAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public bool? CancelAtPeriodEnd { get; set; }
    public string? PlanCode { get; set; }
    public bool? PlanIsActive { get; set; }
}
