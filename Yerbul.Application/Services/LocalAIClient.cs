namespace Yerbul.Application.Services;

public class LocalAIClient : IAIClient {
    public Task<string> AnalyzeTextAsync(string prompt, CancellationToken cancellationToken = default) {
        const string response = """
            {
              "OverallSentiment": "neutral",
              "SentimentScore": 0.00,
              "ServiceScore": null,
              "CleanlinessScore": null,
              "PriceScore": null,
              "AmbianceScore": null,
              "FoodScore": null,
              "Summary": "Local default analysis returned because no AI service is configured."
            }
            """;

        return Task.FromResult(response);
    }

    public Task<string> ChatAsync(string userMessage, CancellationToken cancellationToken = default, string? language = null) {
        return Task.FromResult("Bu geçici bir (Local) cevaptır. Lütfen gerçek bir AI servisi yapılandırın.");
    }

    public Task<string> ExtractIntentAsync(string message, CancellationToken cancellationToken = default) {
        return Task.FromResult(@"{ ""action"": ""chat"", ""chatResponse"": ""Local AI aktif."" }");
    }
}
