namespace Yerbul.Application.DTOs;

public class BusinessCreateDto {
    public int CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public int? CityId { get; set; }
    public int? DistrictId { get; set; }
    public int? NeighborhoodId { get; set; }
}

public class BusinessResponseDto {
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Address { get; set; }
    // Diğer gerekli property'ler (örneğin çevrilmiş description)
}

public class TranslationRequestDto {
    public string Text { get; set; } = string.Empty;
    public string SourceLang { get; set; } = "tr";
    public string TargetLang { get; set; } = string.Empty;
}

public class AIRecommendationRequestDto {
    public int UserId { get; set; }
    public string UserMessage { get; set; } = string.Empty;
    public int CityId { get; set; }
    public int DistrictId { get; set; }
}
