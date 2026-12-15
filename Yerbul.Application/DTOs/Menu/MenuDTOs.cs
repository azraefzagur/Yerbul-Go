namespace Yerbul.Application.DTOs.Menu;

public class MenuCategoryDto {
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public int SortOrder { get; set; }
    public int ItemCount { get; set; }
}

public class ReorderMenuCategoriesRequest {
    public List<int> CategoryIds { get; set; } = [];
}

public class CreateMenuCategoryRequest {
    public string Name { get; set; } = string.Empty;
}

public class UpdateMenuCategoryRequest {
    public string Name { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
}

public class MenuItemDto {
    public int Id { get; set; }
    public int CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsActive { get; set; }
}

public class CreateMenuItemRequest {
    public int CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsActive { get; set; } = true;
}

public class UpdateMenuItemRequest {
    public int CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsActive { get; set; }
}

public class ImportMenuLinkRequest {
    public string Url { get; set; } = string.Empty;
}
