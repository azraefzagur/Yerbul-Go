namespace Yerbul.Domain.Entities;

public class BusinessFollow {
    public int Id { get; set; }
    public int UserId { get; set; }
    public int BusinessId { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class FollowedBusinessSummary {
    public int Id { get; set; }
    public bool IsPlus { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? LogoPath { get; set; }
    public string? CategoryName { get; set; }
    public int FollowerCount { get; set; }
    public DateTime? FollowedAt { get; set; }
}
