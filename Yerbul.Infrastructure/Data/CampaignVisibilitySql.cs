namespace Yerbul.Infrastructure.Data;

public static class CampaignVisibilitySql
{
    // The caller joins Campaigns as c and Businesses as b and supplies Turkey's calendar date as @Today.
    public const string Predicate =
        "c.Status = 'published' AND c.IsActive = 1 " +
        "AND c.StartDate <= @Today " +
        "AND c.EndDate >= @Today " +
        "AND b.IsActive = 1 AND b.IsApproved = 1";

    public const string BusinessIdsQuery =
        "SELECT DISTINCT c.BusinessId FROM Campaigns c " +
        "JOIN Businesses b ON b.Id = c.BusinessId WHERE " + Predicate;
}
