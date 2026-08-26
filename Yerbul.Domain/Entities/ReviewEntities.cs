namespace Yerbul.Domain.Entities;

public class Review {
    public int Id { get; set; }
    public int UserId { get; set; }
    public int BusinessId { get; set; }
    public string Comment { get; set; } = string.Empty;
    public string OriginalLang { get; set; } = "tr";
    public bool IsApproved { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class ReviewSentimentAnalysis {
    public int Id { get; set; }
    public int ReviewId { get; set; }
    
    public string OverallSentiment { get; set; } = string.Empty;
    public decimal SentimentScore { get; set; }
    
    public decimal? ServiceScore { get; set; }
    public decimal? CleanlinessScore { get; set; }
    public decimal? PriceScore { get; set; }
    public decimal? AmbianceScore { get; set; }
    public decimal? FoodScore { get; set; }
    
    public string? AISummary { get; set; }
    public string? RawAIResponse { get; set; }
    
    public DateTime AnalyzedAt { get; set; } = DateTime.UtcNow;
    public string? AIModelVersion { get; set; }
}

public class BusinessAIScore {
    public int Id { get; set; }
    public int BusinessId { get; set; }
    public int TotalReviewCount { get; set; } = 0;
    public int AnalyzedReviewCount { get; set; } = 0;

    public decimal? OverallAIScore { get; set; }
    public decimal? AvgServiceScore { get; set; }
    public decimal? AvgCleanlinessScore { get; set; }
    public decimal? AvgPriceScore { get; set; }
    public decimal? AvgAmbianceScore { get; set; }
    public decimal? AvgFoodScore { get; set; }

    public int PositiveCount { get; set; } = 0;
    public int NeutralCount { get; set; } = 0;
    public int NegativeCount { get; set; } = 0;

    public string? AIProfileSummary { get; set; }

    public DateTime LastCalculatedAt { get; set; } = DateTime.UtcNow;
    public string? AIModelVersion { get; set; }
}
