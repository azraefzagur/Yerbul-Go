using Yerbul.Domain.Entities;

namespace Yerbul.Application.Services;

public static class CampaignPublication
{
    public const string Draft = "draft";
    public const string Published = "published";

    public static bool IsPublished(Campaign campaign) =>
        string.Equals(campaign.Status, Published, StringComparison.OrdinalIgnoreCase);

    public static void SetActive(Campaign campaign, bool isActive)
    {
        if (isActive) campaign.Status = Published;
        else if (!IsPublished(campaign)) campaign.Status = Draft;
        campaign.IsActive = isActive;
    }

    public static string OwnerStatus(Campaign campaign, DateTime utcToday)
    {
        if (!IsPublished(campaign)) return "Draft";
        if (!campaign.IsActive) return "Passive";
        if (campaign.EndDate.Date < utcToday.Date) return "Finished";
        if (campaign.StartDate.Date > utcToday.Date) return "Upcoming";
        return "Active";
    }
}
