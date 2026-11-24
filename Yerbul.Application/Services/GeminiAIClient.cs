using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Yerbul.Application.Services;

public class GeminiAIClient : IYeriIntentClient
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly ILogger<GeminiAIClient> _logger;

    public GeminiAIClient(HttpClient httpClient, IConfiguration configuration, ILogger<GeminiAIClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _apiKey = configuration["GeminiSettings:ApiKey"] ?? string.Empty;
    }

    public async Task<string> AnalyzeTextAsync(string prompt, CancellationToken cancellationToken = default)
    {
        return await CallGeminiApiAsync(prompt, cancellationToken);
    }

    public async Task<string> ChatAsync(string userMessage, CancellationToken cancellationToken = default, string? language = null)
    {
        var replyLanguage = language == "en" ? "English" : language == "ar" ? "Arabic" : "Turkish";
        var systemPrompt = $"You are Yeri, a friendly local discovery assistant. Reply briefly in {replyLanguage}. Do not invent businesses, prices, offers, ratings, distances or verified amenities. User: " + userMessage;
        return await CallGeminiApiAsync(systemPrompt, cancellationToken);
    }

    public async Task<YeriIntent> ExtractYeriIntentAsync(string message, CancellationToken cancellationToken = default)
    {
        var prompt = """
            Classify a local business discovery request. Return ONLY one JSON object without markdown.
            Allowed fields:
            kind: "chat", "search" or "followup" (required).
            categoryTerm: requested business category or name, or null.
            productTerm: explicitly named menu product, or null.
            maxDistanceKm: explicit positive radius up to 100, or null.
            budget: {"amount": positive number, "currency": "TRY"|"USD"|"EUR"|null}, or null.
            campaignOnly: true only if offers are required, not merely preferred.
            openNow: true only if explicitly requested.
            locationRequested: true for explicit nearby/nearest/radius requests.
            nearestFirst: true only for explicit nearest ordering.
            followupAction: "closer", "other", "campaign", "farther", or null.
            Use search for standalone business/product/offer searches, chat for conversation,
            followup for references to previous results. Do not infer amenities or review ratings.
            Do not invent constraints. Optional fields can be omitted. No additional fields.
            User message:
            """;
        var content = await CallGeminiApiAsync(prompt + message, cancellationToken);
        return OllamaAIClient.ParseYeriIntent(content.Replace("```json", "").Replace("```", "").Trim());
    }

    public async Task<string> ExtractIntentAsync(string message, CancellationToken cancellationToken = default)
    {
        if (message.ToLower().Contains("karsilastir") || message.ToLower().Contains("karşılaştır")) {
            return @"{ ""action"": ""followup"", ""followupParams"": { ""action"": ""compare"", ""comparePreference"": ""best"" } }";
        }
        if (message.ToLower().Contains("en yakini") || message.ToLower().Contains("en yakını")) {
            return @"{ ""action"": ""followup"", ""followupParams"": { ""action"": ""compare"", ""comparePreference"": ""closest"" } }";
        }
        var systemPrompt = @"You are a smart search assistant. Extract intent from the user message into strict JSON without markdown formatting. Do not wrap in ```json. Output ONLY valid JSON matching this schema:
{
  ""action"": ""search"" | ""plan"" | ""followup"" | ""chat"" | ""decision"" | ""discovery"",
  ""searchParams"": { 
    ""category"": ""Kafe|Restoran|Market|Alışveriş|Spor"", 
    ""query"": ""extracted raw query"",
    ""maxDistanceKm"": 1.0, 
    ""preferHighRating"": true,
    ""preferOpenNow"": false,
    ""preferCampaign"": false,
    ""pricePreference"": ""affordable"",
    ""attributes"": [""quiet"", ""fast""]
  },
  ""planParams"": {
    ""durationHours"": 4,
    ""city"": ""Istanbul"",
    ""preferences"": [""coffee"", ""sightseeing"", ""food""],
    ""preferAffordable"": true,
    ""preferNearby"": true
  },
  ""followupParams"": { ""action"": ""recommend"" | ""map_focus"" | ""open_detail"" | ""replace_stop"" | ""compare"" | ""show_route"", ""targetIndex"": 1, ""comparePreference"": ""closest"" | ""highest_rated"" | ""best"" | ""campaign"" },
  ""chatResponse"": ""If action is chat, natural response from Yeri""
}

RULES:
- If user has a short time (e.g. 1 hour) and wants ONE activity (e.g. '1 saatim var kahve'), use 'decision' action.
- If user wants multiple activities (e.g. 'yemek yiyip kahve içmek') or has >1 hour, use 'plan' action and set 'durationHours'.
- If user asks 'Bugün ne yapabilirim?' or for general discovery, use 'discovery' action.
- If user asks to change the second stop ('İkinci durağı değiştir'), use followup with action 'replace_stop' and targetIndex 2.
- If user asks 'Çok para harcamak istemiyorum', set pricePreference to 'affordable' and preferCampaign to true.
User message: " + message;
        return await CallGeminiApiAsync(systemPrompt, cancellationToken);
    }

    private async Task<string> CallGeminiApiAsync(string prompt, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_apiKey))
        {
            _logger.LogWarning("Gemini API Key is missing. Returning fallback response.");
            return "Şu anda API anahtarım olmadığı için sana cevap veremiyorum! Lütfen appsettings.json dosyasına GeminiSettings:ApiKey ekle!";
        }

        var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={_apiKey}";

        var requestBody = new
        {
            contents = new[]
            {
                new
                {
                    parts = new[]
                    {
                        new { text = prompt }
                    }
                }
            }
        };

        try
        {
            var response = await _httpClient.PostAsJsonAsync(url, requestBody, cancellationToken);
            response.EnsureSuccessStatusCode();

            var jsonResponse = await response.Content.ReadAsStringAsync(cancellationToken);
            var node = JsonNode.Parse(jsonResponse);
            
            var text = node?["candidates"]?[0]?["content"]?["parts"]?[0]?["text"]?.ToString();
            
            return text ?? "Üzgünüm, şu an ne diyeceğimi bilemedim!";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Gemini API call failed.");
            return "Hata oluştu! Daha sonra tekrar dener misin?";
        }
    }
}
