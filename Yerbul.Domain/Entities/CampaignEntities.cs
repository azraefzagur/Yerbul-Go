namespace Yerbul.Domain.Entities;

public class Campaign {
    public int Id { get; set; }
    public int BusinessId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Conditions { get; set; }
    public string OriginalLang { get; set; } = "tr";
    public int? FixedPrice { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string StartTime { get; set; } = "00:00";
    public string EndTime { get; set; } = "23:59";
    public string Status { get; set; } = "draft";
    public string? CampaignType { get; set; }
    public string? BadgeText { get; set; }
    public string? ImageUrl { get; set; }
    public int ViewCount { get; set; } = 0;
    public int UsageCount { get; set; } = 0;
    public int? DiscountRate { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsFeatured { get; set; } = false;
    public DateTime? FeaturedUntil { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class CampaignImage {
    public int Id { get; set; }
    public int CampaignId { get; set; }
    public string Path { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class CampaignView {
    public int Id { get; set; }
    public int CampaignId { get; set; }
    public int? ViewerId { get; set; }
    public DateTime ViewedAt { get; set; } = DateTime.UtcNow;
}
