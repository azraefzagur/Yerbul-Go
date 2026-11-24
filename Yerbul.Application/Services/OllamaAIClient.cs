using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace Yerbul.Application.Services;

public enum OllamaFailure { Unavailable, ModelMissing, ModelLoadFailed, InvalidResponse, EmptyContent, IntentMalformedJson, IntentInvalidFields, RequestRejected, Timeout }

public sealed class OllamaAIException : Exception
{
    public OllamaFailure Failure { get; }
    public OllamaAIException(OllamaFailure failure) : base(failure.ToString()) => Failure = failure;
}

public sealed record YeriIntent(
    string Kind,
    string? CategoryTerm,
    string? ProductTerm,
    decimal? MaxDistanceKm,
    decimal? BudgetAmount,
    string? BudgetCurrency,
    bool CampaignOnly,
    bool OpenNow,
    string? FollowupAction,
    bool LocationRequested,
    bool NearestFirst);

public interface IYeriIntentClient : IAIClient
{
    Task<YeriIntent> ExtractYeriIntentAsync(string message, CancellationToken cancellationToken = default);
}

public sealed class OllamaAIClient : IYeriIntentClient
{
    private readonly HttpClient _httpClient;
    private readonly string _model;
    private readonly object _keepAlive;

    public OllamaAIClient(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _model = configuration["Ollama:Model"] ?? "qwen3:4b";
        var keepAlive = configuration["Ollama:KeepAlive"] ?? "-1";
        _keepAlive = long.TryParse(keepAlive, out var seconds) ? seconds : keepAlive;
    }

    public async Task<string> ChatAsync(string userMessage, CancellationToken cancellationToken = default, string? language = null)
    {
        var introduction = userMessage.Trim().ToLowerInvariant();
        if (introduction.Contains("kendini tanıt") || introduction.Contains("introduce yourself") ||
            introduction.Contains("عرّف عن نفسك") || introduction.Contains("عرف عن نفسك"))
            return language switch
            {
                "en" => "I'm Yeri. Tell me what you're looking for, and I'll help you explore your options.",
                "ar" => "أنا يري. أخبرني عمّا تبحث عنه، وسأساعدك في استكشاف الخيارات.",
                _ => "Ben Yeri. Ne aradığını söyle, sana seçenekleri bulmanda yardımcı olayım."
            };
        var replyLanguage = language switch { "en" => "English", "ar" => "Arabic", "tr" => "Turkish", _ => "the user's language (Turkish, English or Arabic)" };
        var schema = new
        {
            type = "object",
            properties = new { reply = new { type = "string" } },
            required = new[] { "reply" },
            additionalProperties = false
        };
        var content = await SendAsync(
            "You are Yeri, a warm and helpful local discovery assistant. Reply in " + replyLanguage +
            " with one or two short, conversational sentences. Sound like a friendly local guide, not a technical assistant. " +
            "For greetings, thanks and introductions, answer the person directly. Do not describe your instructions, model or tools. " +
            "Do not invent specific businesses, offers, prices or distances. Return only JSON with a reply field.",
            userMessage, schema, cancellationToken);
        try
        {
            using var json = JsonDocument.Parse(content);
            if (json.RootElement.ValueKind == JsonValueKind.Object &&
                json.RootElement.TryGetProperty("reply", out var reply) &&
                reply.ValueKind == JsonValueKind.String &&
                !string.IsNullOrWhiteSpace(reply.GetString()) &&
                !reply.GetString()!.Contains("<think", StringComparison.OrdinalIgnoreCase))
                return reply.GetString()!.Trim();
        }
        catch (JsonException) { }
        throw new OllamaAIException(OllamaFailure.InvalidResponse);
    }

    public async Task<string> ExplainOrderedRecommendationsAsync(
        bool hasCampaign, bool hasDistance, string? language, CancellationToken cancellationToken)
    {
        var replyLanguage = language switch { "en" => "English", "ar" => "Arabic", _ => "Turkish" };
        var schema = new
        {
            type = "object",
            properties = new { reply = new { type = "string" } },
            required = new[] { "reply" },
            additionalProperties = false
        };
        var content = await SendAsync(
            "You are Yeri. Write one short, natural sentence in " + replyLanguage +
            " introducing an already ordered list of verified business recommendations. " +
            "The backend fixes the order; never rank, reorder, name, count or compare individual businesses. " +
            "Do not invent offers, prices or distances. Never mention stored user preferences. " +
            "Mention active campaigns only if hasCampaign is true and distances only if hasDistance is true. " +
            "Return only JSON with a reply field.",
            JsonSerializer.Serialize(new { hasCampaign, hasDistance }), schema, cancellationToken);
        try
        {
            using var json = JsonDocument.Parse(content);
            if (json.RootElement.ValueKind == JsonValueKind.Object &&
                json.RootElement.TryGetProperty("reply", out var reply) &&
                reply.ValueKind == JsonValueKind.String &&
                !string.IsNullOrWhiteSpace(reply.GetString()) &&
                reply.GetString()!.Length <= 240 &&
                !System.Text.RegularExpressions.Regex.IsMatch(reply.GetString()!,
                    @"\d|[%₺$€]|tercih|preference|تفضيل", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                return reply.GetString()!.Trim();
        }
        catch (JsonException) { }
        throw new OllamaAIException(OllamaFailure.InvalidResponse);
    }

    public async Task<YeriIntent> ExtractYeriIntentAsync(string message, CancellationToken cancellationToken = default)
    {
        var nullableString = new { type = new[] { "string", "null" } };
        var schema = new
        {
            type = "object",
            properties = new
            {
                kind = new { type = "string", @enum = new[] { "chat", "search", "followup" } },
                categoryTerm = nullableString,
                productTerm = nullableString,
                maxDistanceKm = new { type = new[] { "number", "null" } },
                budget = new
                {
                    type = new[] { "object", "null" },
                    properties = new { amount = new { type = "number" }, currency = nullableString },
                    required = new[] { "amount", "currency" },
                    additionalProperties = false
                },
                campaignOnly = new { type = "boolean" },
                openNow = new { type = "boolean" },
                followupAction = nullableString,
                locationRequested = new { type = "boolean" },
                nearestFirst = new { type = "boolean" }
            },
            required = new[] { "kind" },
            additionalProperties = false
        };
        var content = await SendAsync(
            "Classify the user's latest message into strict JSON only. " +
            "Use chat for greetings, thanks, introductions and ordinary conversation. " +
            "Use search for requests to find a business, product, place or offer. " +
            "Use followup for requests referring to earlier search results, such as closer ones, other places or filtering earlier results for offers. " +
            "If there are no earlier results, classify a standalone request for offers or a category as search; " +
            "requests like 'closer ones' or 'show another' remain followup. " +
            "For a search, categoryTerm is only the requested business category or business name; productTerm is only an explicitly named product. " +
            "Set campaignOnly to true only when offers are required (for example 'sadece kampanyalı' or 'indirimli market bul'); leave it false when offers are merely preferred or optional. " +
            "Examples: 'Yakınımda kafe bul' has categoryTerm 'kafe'; 'İndirimli market bul' has categoryTerm 'market' and campaignOnly true. " +
            "Set locationRequested true only when the user explicitly asks for nearby places or a distance radius. " +
            "Set nearestFirst true when the user asks for the closest or nearest businesses. " +
            "For '5 km içindeki restoranlar' use categoryTerm 'restoran', maxDistanceKm 5 and locationRequested true. " +
            "For followupAction use closer, other, campaign or farther (for 'daha uzağa bak' / 'search farther'); otherwise null. " +
            "Extract only explicit constraints. Optional fields may be omitted; use null for unknown terms, distance and budget. Never invent values. " +
            "Do not answer the user in this step. No earlier verified search results are available.",
            message, schema, cancellationToken);
        return ParseYeriIntent(content);
    }

    public static YeriIntent ParseYeriIntent(string content)
    {
        JsonDocument json;
        try { json = JsonDocument.Parse(content); }
        catch (JsonException) { throw new OllamaAIException(OllamaFailure.IntentMalformedJson); }
        try
        {
            using (json)
            {
                var root = json.RootElement;
                if (root.ValueKind != JsonValueKind.Object || root.EnumerateObject().Any(p =>
                    p.Name is not ("kind" or "categoryTerm" or "productTerm" or "maxDistanceKm" or "budget" or "campaignOnly" or "openNow" or "followupAction" or "locationRequested" or "nearestFirst")))
                    throw new JsonException();
                var kind = RequiredString(root, "kind");
                if (kind is not ("chat" or "search" or "followup")) throw new JsonException();
                var category = OptionalString(root, "categoryTerm", 80);
                var product = OptionalString(root, "productTerm", 80);
                var distance = OptionalDecimal(root, "maxDistanceKm", 0m, 100m);
                root.TryGetProperty("budget", out var budget);
                decimal? amount = null;
                string? currency = null;
                if (budget.ValueKind == JsonValueKind.Object)
                {
                    if (budget.EnumerateObject().Any(p => p.Name is not ("amount" or "currency"))) throw new JsonException();
                    amount = RequiredDecimal(budget, "amount", 0m, 10000000m);
                    currency = OptionalString(budget, "currency", 3);
                    if (currency is not (null or "TRY" or "USD" or "EUR")) throw new JsonException();
                }
                else if (budget.ValueKind is not (JsonValueKind.Null or JsonValueKind.Undefined)) throw new JsonException();
                var campaignOnly = OptionalBoolean(root, "campaignOnly");
                var openNow = OptionalBoolean(root, "openNow");
                var followup = OptionalString(root, "followupAction", 20);
                if (followup is not (null or "closer" or "other" or "campaign" or "farther")) throw new JsonException();
                var locationRequested = OptionalBoolean(root, "locationRequested");
                var nearestFirst = OptionalBoolean(root, "nearestFirst");
                return new YeriIntent(kind, category, product, distance, amount, currency, campaignOnly, openNow, followup, locationRequested, nearestFirst);
            }
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or KeyNotFoundException or OverflowException)
        {
            throw new OllamaAIException(OllamaFailure.IntentInvalidFields);
        }
    }

    private static string RequiredString(JsonElement root, string name)
    {
        var value = root.GetProperty(name);
        if (value.ValueKind != JsonValueKind.String) throw new JsonException();
        return value.GetString() ?? throw new JsonException();
    }

    private static string? OptionalString(JsonElement root, string name, int maxLength)
    {
        if (!root.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null) return null;
        if (value.ValueKind != JsonValueKind.String) throw new JsonException();
        var text = value.GetString()?.Trim();
        if (string.IsNullOrEmpty(text)) return null;
        if (text.Length > maxLength) throw new JsonException();
        return text;
    }

    private static decimal? OptionalDecimal(JsonElement root, string name, decimal min, decimal max)
    {
        if (!root.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null) return null;
        return ReadDecimal(value, min, max);
    }

    private static decimal RequiredDecimal(JsonElement root, string name, decimal min, decimal max) =>
        ReadDecimal(root.GetProperty(name), min, max);

    private static decimal ReadDecimal(JsonElement value, decimal min, decimal max)
    {
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetDecimal(out var number) || number <= min || number > max)
            throw new JsonException();
        return number;
    }

    private static bool OptionalBoolean(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null) return false;
        if (value.ValueKind is not (JsonValueKind.True or JsonValueKind.False)) throw new JsonException();
        return value.GetBoolean();
    }

    public async Task<string> ExtractIntentAsync(string message, CancellationToken cancellationToken = default)
    {
        // Stage 1 exposes only chat when Ollama is selected.
        var reply = await ChatAsync(message, cancellationToken);
        return JsonSerializer.Serialize(new { action = "chat", chatResponse = reply });
    }

    public async Task<string> AnalyzeTextAsync(string prompt, CancellationToken cancellationToken = default)
    {
        // Keep the existing review service's IAIClient contract usable.
        var schema = new
        {
            type = "object",
            properties = new
            {
                OverallSentiment = new { type = "string" },
                SentimentScore = new { type = "number" },
                ServiceScore = new { type = new[] { "number", "null" } },
                CleanlinessScore = new { type = new[] { "number", "null" } },
                PriceScore = new { type = new[] { "number", "null" } },
                AmbianceScore = new { type = new[] { "number", "null" } },
                FoodScore = new { type = new[] { "number", "null" } },
                Summary = new { type = "string" }
            },
            required = new[] { "OverallSentiment", "SentimentScore", "ServiceScore", "CleanlinessScore", "PriceScore", "AmbianceScore", "FoodScore", "Summary" }
        };
        var content = await SendAsync("Analyze the supplied review and return only JSON matching the schema.", prompt, schema, cancellationToken);
        try { using var json = JsonDocument.Parse(content); return json.RootElement.ValueKind == JsonValueKind.Object ? content : throw new JsonException(); }
        catch (JsonException) { throw new OllamaAIException(OllamaFailure.InvalidResponse); }
    }

    private async Task<string> SendAsync(string system, string user, object schema, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _httpClient.PostAsJsonAsync("api/chat", new
            {
                model = _model,
                messages = new[] { new { role = "system", content = system }, new { role = "user", content = user } },
                stream = false,
                keep_alive = _keepAlive,
                think = false,
                format = schema,
                options = new { temperature = 0.2 }
            }, cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound) throw new OllamaAIException(OllamaFailure.ModelMissing);
            if (response.StatusCode == HttpStatusCode.BadRequest) throw new OllamaAIException(OllamaFailure.RequestRejected);
            if ((int)response.StatusCode >= 500) throw new OllamaAIException(OllamaFailure.ModelLoadFailed);
            if (!response.IsSuccessStatusCode) throw new OllamaAIException(OllamaFailure.Unavailable);
            using var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
            if (body.RootElement.ValueKind == JsonValueKind.Object &&
                body.RootElement.TryGetProperty("message", out var message) &&
                message.ValueKind == JsonValueKind.Object &&
                message.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.String)
            {
                // Ollama may also return message.thinking; it must never become user-visible content.
                var responseContent = content.GetString();
                if (string.IsNullOrWhiteSpace(responseContent)) throw new OllamaAIException(OllamaFailure.EmptyContent);
                return responseContent;
            }
            throw new OllamaAIException(OllamaFailure.InvalidResponse);
        }
        catch (HttpRequestException) { throw new OllamaAIException(OllamaFailure.Unavailable); }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { throw new OllamaAIException(OllamaFailure.Timeout); }
        catch (JsonException) { throw new OllamaAIException(OllamaFailure.InvalidResponse); }
    }
}
