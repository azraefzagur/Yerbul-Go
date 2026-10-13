using System.Collections.Generic;

namespace Yerbul.Application.DTOs.Menu;

public class MenuImportAnalysisResult {
    public List<MenuImportCategoryResult> Categories { get; set; } = new();
}

public class MenuImportCategoryResult {
    public string Name { get; set; } = string.Empty;
    public List<MenuImportItemResult> Items { get; set; } = new();
}

public class MenuImportItemResult {
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public string? Currency { get; set; }
    public double? Confidence { get; set; }
}
