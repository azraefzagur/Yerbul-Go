using System.Text.Json;
using Yerbul.Domain.Entities;
using Yerbul.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace Yerbul.Application.Services;

// AI API'den dönecek JSON formatı için DTO
public class AIAnalysisResultDto {
    public string OverallSentiment { get; set; } = "neutral";
    public decimal SentimentScore { get; set; }
    public decimal? ServiceScore { get; set; }
    public decimal? CleanlinessScore { get; set; }
    public decimal? PriceScore { get; set; }
    public decimal? AmbianceScore { get; set; }
    public decimal? FoodScore { get; set; }
    public string Summary { get; set; } = string.Empty;
}

public class ReviewAIScoringService {
    private readonly IReviewRepository _reviewRepository;
    private readonly IAIScoreRepository _aiScoreRepository;
    private readonly ILogger<ReviewAIScoringService> _logger;
    // Dış AI API (OpenAI/Gemini) servisine istek atacak HttpClient veya SDK sarmalayıcısı
    private readonly IAIClient _aiClient; 

    public ReviewAIScoringService(
        IReviewRepository reviewRepository,
        IAIScoreRepository aiScoreRepository,
        IAIClient aiClient,
        ILogger<ReviewAIScoringService> logger) {
        _reviewRepository = reviewRepository;
        _aiScoreRepository = aiScoreRepository;
        _aiClient = aiClient;
        _logger = logger;
    }

    /// <summary>
    /// Admin bir yorumu onayladığında tetiklenir.
    /// Yorum AI tarafından analiz edilir ve işletme puanları yeniden hesaplanır.
    /// </summary>
    public async Task ProcessApprovedReviewAsync(int reviewId, int businessId, string commentText) {
        try {
            // 1. Yapay Zekaya (LLM) yorumu gönder ve yapılandırılmış JSON formatında analiz iste
            var prompt = $@"
                Lütfen aşağıdaki müşteri yorumunu analiz et. 
                Şu metrikler için 0.00 ile 10.00 arası puan ver: Hizmet (Service), Temizlik (Cleanliness), Fiyat (Price), Ortam (Ambiance) ve Yemek (Food - sadece restoransa). Bahsedilmeyen metrikleri null bırak.
                Genel duygu durumunu (positive, neutral, negative) ve -1.00 ile +1.00 arası duygu skorunu belirle.
                Sonucu sadece JSON formatında dön.
                
                Yorum: '{commentText}'";
            
            var aiResponseJson = await _aiClient.AnalyzeTextAsync(prompt);
            var analysisResult = JsonSerializer.Deserialize<AIAnalysisResultDto>(aiResponseJson);

            if (analysisResult == null) throw new Exception("AI analiz sonucu boş döndü.");

            // 2. Analiz sonucunu ReviewSentimentAnalysis tablosuna kaydet
            var sentiment = new ReviewSentimentAnalysis {
                ReviewId = reviewId,
                OverallSentiment = analysisResult.OverallSentiment,
                SentimentScore = analysisResult.SentimentScore,
                ServiceScore = analysisResult.ServiceScore,
                CleanlinessScore = analysisResult.CleanlinessScore,
                PriceScore = analysisResult.PriceScore,
                AmbianceScore = analysisResult.AmbianceScore,
                FoodScore = analysisResult.FoodScore,
                AISummary = analysisResult.Summary,
                RawAIResponse = aiResponseJson,
                AnalyzedAt = DateTime.UtcNow,
                AIModelVersion = "GPT-4o / Gemini-1.5"
            };

            // Not: Pratikte bu kayıt IReviewSentimentRepository üzerinden kaydedilir
            // await _sentimentRepository.AddAsync(sentiment);

            // 3. İşletmenin genel AI Puanını (BusinessAIScores) yeniden hesapla
            await RecalculateBusinessScoresAsync(businessId);
            
            _logger.LogInformation($"Review {reviewId} başarıyla AI ile analiz edildi.");
        }
        catch (Exception ex) {
            _logger.LogError(ex, $"Review {reviewId} analiz edilirken hata oluştu.");
        }
    }

    private async Task RecalculateBusinessScoresAsync(int businessId) {
        // Tüm onaylanmış ve AI tarafından analiz edilmiş yorumların skorlarını veritabanından çek
        // var allSentiments = await _sentimentRepository.GetByBusinessIdAsync(businessId);
        
        // (Mock verilerle hesaplama senaryosu)
        var totalReviews = 5; 
        var analyzedReviews = 5;

        // Kurallar gereği, eğer yorum sayısı 3'ten azsa Puan GÖSTERİLMEZ (NULL döneriz)
        if (analyzedReviews < 3) {
            var emptyScore = new BusinessAIScore {
                BusinessId = businessId,
                TotalReviewCount = totalReviews,
                AnalyzedReviewCount = analyzedReviews,
                OverallAIScore = null // Yetersiz veri
            };
            await _aiScoreRepository.UpsertAsync(emptyScore);
            return;
        }

        // Eğer 3 veya daha fazla yorum varsa matematiksel ortalamayı hesapla
        // Tüm Sentiment puanlarının ortalaması (örneğin ServiceScore'ların ortalaması vs.)
        // Genel AI Skoru (OverallAIScore) hesaplaması için ağırlıklı bir algoritma kullanılabilir:
        // Örn: (Service * 0.3) + (Cleanliness * 0.3) + (Price * 0.2) + (Ambiance * 0.2)
        
        decimal newOverallScore = 8.75m; // Hesaplanan mock değer

        var updatedScore = new BusinessAIScore {
            BusinessId = businessId,
            TotalReviewCount = totalReviews,
            AnalyzedReviewCount = analyzedReviews,
            OverallAIScore = newOverallScore,
            AvgServiceScore = 8.5m,
            AvgCleanlinessScore = 9.0m,
            // ... diğer ortalamalar
            PositiveCount = 4,
            NeutralCount = 1,
            NegativeCount = 0,
            AIProfileSummary = "Müşteriler genel olarak temizliği ve hizmeti övüyor.",
            LastCalculatedAt = DateTime.UtcNow
        };

        // Veritabanına (BusinessAIScores tablosuna) yaz
        await _aiScoreRepository.UpsertAsync(updatedScore);
    }
}

// Dış API ile iletişim kuracak arayüz örneği
public interface IAIClient {
    Task<string> AnalyzeTextAsync(string prompt, CancellationToken cancellationToken = default);
    Task<string> ChatAsync(string userMessage, CancellationToken cancellationToken = default, string? language = null);
    Task<string> ExtractIntentAsync(string message, CancellationToken cancellationToken = default);
}
