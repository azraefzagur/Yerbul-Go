namespace Yerbul.Domain.Entities;

public class Business {
    public int Id { get; set; }
    public int OwnerUserId { get; set; }
    public int? CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string OriginalLang { get; set; } = "tr";
    public string? Phone { get; set; }
    public string? Address { get; set; }

    public int? CityId { get; set; }
    public int? DistrictId { get; set; }
    public int? NeighborhoodId { get; set; }

    public TimeSpan? OpenTime { get; set; }
    public TimeSpan? CloseTime { get; set; }
    public string WorkingDays { get; set; } = "Pzt,Sal,Çar,Per,Cum,Cmt";
    
    public string? Website { get; set; }
    public string? Instagram { get; set; }
    public string? Facebook { get; set; }
    public string? Twitter { get; set; }
    public string? VideoUrl { get; set; }
    
    public string? Services { get; set; } // JSON
    public string? Amenities { get; set; } // JSON
    public string? PriceRange { get; set; }
    public string? LogoPath { get; set; }
    public string? CoverImagePath { get; set; }

    public bool IsApproved { get; set; } = false;
    public string? RejectionReason { get; set; }
    public bool IsActive { get; set; } = true;

    public bool IsFeatured { get; set; } = false;
    public DateTime? FeaturedUntil { get; set; }
    public DateTime? CategoryFeaturedUntil { get; set; }

    public string? SubscriptionPlan { get; set; }
    public DateTime? SubscriptionEndDate { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public decimal? Rating { get; set; }
    public bool IsPlus { get; set; }
}

public class BusinessGallery {
    public int Id { get; set; }
    public int BusinessId { get; set; }
    public string Path { get; set; } = string.Empty;
    public string Category { get; set; } = "general";
    public int SortOrder { get; set; } = 0;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class BusinessView {
    public int Id { get; set; }
    public int BusinessId { get; set; }
    public int? ViewerId { get; set; }
    public DateTime ViewedAt { get; set; } = DateTime.UtcNow;
}
