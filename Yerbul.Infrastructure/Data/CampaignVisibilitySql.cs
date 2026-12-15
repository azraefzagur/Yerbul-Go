namespace Yerbul.Infrastructure.Data;

public static class CampaignVisibilitySql
{
    // The caller joins Campaigns as c and Businesses as b and supplies Turkey's calendar date as @Today.
    public const string Predicate =
        "c.Status = 'published' AND c.IsActive = 1 " +
        "AND c.StartDate <= @Today " +
        "AND c.EndDate >= @Today " +
        "AND (c.StartTime IS NULL OR TRY_CONVERT(time(0), c.StartTime) IS NOT NULL) " +
        "AND (c.EndTime IS NULL OR TRY_CONVERT(time(0), c.EndTime) IS NOT NULL) " +
        "AND COALESCE(TRY_CONVERT(time(0), c.StartTime), CONVERT(time(0), '00:00')) " +
        "<= COALESCE(TRY_CONVERT(time(0), c.EndTime), CONVERT(time(0), '23:59')) " +
        "AND CONVERT(time(0), SYSDATETIMEOFFSET() AT TIME ZONE 'Turkey Standard Time') " +
        "BETWEEN COALESCE(TRY_CONVERT(time(0), c.StartTime), CONVERT(time(0), '00:00')) " +
        "AND COALESCE(TRY_CONVERT(time(0), c.EndTime), CONVERT(time(0), '23:59')) " +
        "AND b.IsActive = 1 AND b.IsApproved = 1";

    public const string BusinessIdsQuery =
        "SELECT DISTINCT c.BusinessId FROM Campaigns c " +
        "JOIN Businesses b ON b.Id = c.BusinessId WHERE " + Predicate;
}
