using Yerbul.Application.Services;
using Yerbul.Domain;
using Yerbul.Domain.Entities;

var today = new DateTime(2026, 11, 23);
Check(TurkeyClock.DateAt(new DateTimeOffset(2026, 11, 22, 20, 59, 0, TimeSpan.Zero)) == today.AddDays(-1),
    "Before Turkey midnight must use the previous calendar date.");
Check(TurkeyClock.DateAt(new DateTimeOffset(2026, 11, 22, 21, 0, 0, TimeSpan.Zero)) == today,
    "Turkey midnight must advance the campaign calendar date.");
var campaign = new Campaign { StartDate = today, EndDate = today.AddDays(2), Status = "draft", IsActive = true };

Check(CampaignPublication.OwnerStatus(campaign, today) == "Draft", "Legacy draft must not appear active.");
CampaignPublication.SetActive(campaign, false);
Check(campaign.Status == "draft" && !campaign.IsActive, "Saving a draft must keep it unpublished.");

CampaignPublication.SetActive(campaign, true);
Check(campaign.Status == "published" && campaign.IsActive, "Publishing must set both fields.");
Check(CampaignPublication.OwnerStatus(campaign, today) == "Active", "Current published campaign must be active.");

CampaignPublication.SetActive(campaign, false);
Check(campaign.Status == "published" && !campaign.IsActive, "Pausing must preserve published history.");
Check(CampaignPublication.OwnerStatus(campaign, today) == "Passive", "Paused campaign must be passive.");

CampaignPublication.SetActive(campaign, true);
Check(CampaignPublication.OwnerStatus(campaign, today.AddDays(-1)) == "Upcoming", "Future campaign must be upcoming.");
Check(CampaignPublication.OwnerStatus(campaign, today.AddDays(3)) == "Finished", "Expired campaign must be finished.");

Console.WriteLine("Campaign publication checks passed.");

static void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}
