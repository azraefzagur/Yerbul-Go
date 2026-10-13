namespace Yerbul.Domain.Entities;

public class Favorite {
    public int Id { get; set; }
    public int UserId { get; set; }
    public int? BusinessId { get; set; }
    public int? CampaignId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Notification {
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = "campaign";
    public int? CampaignId { get; set; }
    public int? BusinessId { get; set; }
    public bool IsRead { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Payment {
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Kind { get; set; } = string.Empty;
    public int AmountCents { get; set; }
    public string Currency { get; set; } = "TRY";
    public string? Provider { get; set; }
    public string? ProviderRef { get; set; }
    public string Status { get; set; } = "pending";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class UserBusinessVisit {
    public int Id { get; set; }
    public int UserId { get; set; }
    public int BusinessId { get; set; }
    public DateTime VisitedAt { get; set; } = DateTime.UtcNow;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
