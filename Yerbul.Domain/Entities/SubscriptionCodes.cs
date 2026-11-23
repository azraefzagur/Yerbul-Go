namespace Yerbul.Domain.Entities;

// Canonical lowercase values are enforced by migration 016's binary-collated columns.
public static class SubscriptionStatusCodes
{
    public const string Pending = "pending";
    public const string Scheduled = "scheduled";
    public const string Active = "active";
    public const string Cancelled = "cancelled";
    public const string Expired = "expired";
}

public static class SubscriptionPlanCodes
{
    public const string Plus = "plus";
    public const string Standard = "standard";
}
