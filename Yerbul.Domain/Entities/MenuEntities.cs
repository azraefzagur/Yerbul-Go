using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Yerbul.Domain.Entities;

public class MenuCategory {
    public int Id { get; set; }
    public int BusinessId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public int SortOrder { get; set; } = 0;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class MenuItem {
    public int Id { get; set; }
    public int BusinessId { get; set; }
    public int CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; } = 0;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class MenuSource {
    public int Id { get; set; }
    public int BusinessId { get; set; }
    public string Type { get; set; } = string.Empty; // 'PDF', 'URL', 'IMAGE'
    public string? SourceUrl { get; set; }
    public string? FilePath { get; set; }
    public string? OriginalFileName { get; set; }
    public string Status { get; set; } = "pending";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    // AI Import fields
    public DateTime? ProcessedAt { get; set; }
    public string? ProcessingError { get; set; }
    public string? ExtractedDataJson { get; set; }
    public int DetectedCategoryCount { get; set; } = 0;
    public int DetectedItemCount { get; set; } = 0;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation property for Dapper multiple mapping or manual mapping
    [NotMapped] // Assuming Dapper.Contrib or similar is used, ignore on insert
    public List<MenuSourceFile> Files { get; set; } = new();
}

public class MenuSourceFile {
    public int Id { get; set; }
    public int SourceId { get; set; }
    public string FilePath { get; set; } = string.Empty;
    public string? OriginalFileName { get; set; }
}

public class ImportMenuSourceRequest {
    public List<ImportMenuCategoryRequest> Categories { get; set; } = new();
}

public class ImportMenuCategoryRequest {
    public bool Selected { get; set; }
    public string Name { get; set; } = string.Empty;
    public int? ExistingCategoryId { get; set; }
    public List<ImportMenuItemRequest> Items { get; set; } = new();
}

public class ImportMenuItemRequest {
    public bool Selected { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
}
