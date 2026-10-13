namespace Yerbul.Domain.Entities;

public sealed class AdminBusinessApplication {
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? CategoryName { get; set; }
    public string? OwnerEmail { get; set; }
    public string? OwnerName { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? CityName { get; set; }
    public string? DistrictName { get; set; }
    public string? TaxNumber { get; set; }
    public string? TaxOffice { get; set; }
    public string? RejectionReason { get; set; }
    public string Status { get; set; } = "pending";
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class AdminBusinessDecision {
    public int Id { get; set; }
    public int BusinessId { get; set; }
    public int AdminUserId { get; set; }
    public string Decision { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public DateTime DecisionAtUtc { get; set; }
}

public sealed class AdminBusinessCounts {
    public int Pending { get; set; }
    public int Approved { get; set; }
    public int Rejected { get; set; }
}
