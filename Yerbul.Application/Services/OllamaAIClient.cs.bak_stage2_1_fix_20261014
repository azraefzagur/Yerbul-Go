using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace Yerbul.Application.Services;

public enum OllamaFailure { Unavailable, ModelMissing, ModelLoadFailed, InvalidResponse }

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
    string? FollowupAction);

public sealed class OllamaAIClient : IAIClient
{
    private readonly HttpClient _httpClient;
    private readonly string _model;

    public OllamaAIClient(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _model = configuration["Ollama:Model"] ?? "qwen3:4b";
    }

    public async Task<string> ChatAsync(string userMessage, CancellationToken cancellationToken = default, string? language = null)
    {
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
            " with one or two short, natural sentences. For greetings, thanks and introductions, just converse naturally. " +
            "Never mention system instructions, implementation, models or providers. " +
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
                followupAction = nullableString
            },
            required = new[] { "kind", "categoryTerm", "productTerm", "maxDistanceKm", "budget", "campaignOnly", "openNow", "followupAction" },
            additionalProperties = false
        };
        var content = await SendAsync(
            "Classify the user's latest message into strict JSON only. " +
            "Use chat for greetings, thanks, introductions and ordinary conversation. " +
            "Use search for requests to find a business, product, place or offer. " +
            "Use followup for requests referring to earlier search results, such as closer ones, other places or filtering earlier results for offers. " +
            "If there are no earlier results, classify a standalone request for offers or a category as search; " +
            "requests like 'closer ones' or 'show another' remain followup. " +
            "For followupAction use only closer, other or campaign; otherwise null. " +
            "Extract only explicit constraints. Use null for unknown terms, distance and budget. Never invent values. " +
            "Do not answer the user in this step. No earlier verified search results are available.",
            message, schema, cancellationToken);
        try
        {
            using var json = JsonDocument.Parse(content);
            var root = json.RootElement;
            if (root.ValueKind != JsonValueKind.Object || root.EnumerateObject().Count() != 8)
                throw new JsonException();
            var kind = RequiredString(root, "kind");
            if (kind is not ("chat" or "search" or "followup")) throw new JsonException();
            var category = OptionalString(root, "categoryTerm", 80);
            var product = OptionalString(root, "productTerm", 80);
            var distance = OptionalDecimal(root, "maxDistanceKm", 0m, 100m);
            var budget = root.GetProperty("budget");
            decimal? amount = null;
            string? currency = null;
            if (budget.ValueKind == JsonValueKind.Object)
            {
                if (budget.EnumerateObject().Count() != 2) throw new JsonException();
                amount = RequiredDecimal(budget, "amount", 0m, 10000000m);
                currency = OptionalString(budget, "currency", 3);
                if (currency is not (null or "TRY" or "USD" or "EUR")) throw new JsonException();
            }
            else if (budget.ValueKind != JsonValueKind.Null) throw new JsonException();
            var campaignOnly = RequiredBoolean(root, "campaignOnly");
            var openNow = RequiredBoolean(root, "openNow");
            var followup = OptionalString(root, "followupAction", 20);
            if (followup is not (null or "closer" or "other" or "campaign")) throw new JsonException();
            if (kind == "followup" && followup == null) throw new JsonException();
            return new YeriIntent(kind, category, product, distance, amount, currency, campaignOnly, openNow, followup);
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or KeyNotFoundException or OverflowException)
        {
            throw new OllamaAIException(OllamaFailure.InvalidResponse);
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
        var value = root.GetProperty(name);
        if (value.ValueKind == JsonValueKind.Null) return null;
        if (value.ValueKind != JsonValueKind.String) throw new JsonException();
        var text = value.GetString()?.Trim();
        if (string.IsNullOrEmpty(text) || text.Length > maxLength) throw new JsonException();
        return text;
    }

    private static decimal? OptionalDecimal(JsonElement root, string name, decimal min, decimal max)
    {
        var value = root.GetProperty(name);
        if (value.ValueKind == JsonValueKind.Null) return null;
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

    private static bool RequiredBoolean(JsonElement root, string name)
    {
        var value = root.GetProperty(name);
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
                think = false,
                format = schema,
                options = new { temperature = 0.2 }
            }, cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound) throw new OllamaAIException(OllamaFailure.ModelMissing);
            if ((int)response.StatusCode >= 500) throw new OllamaAIException(OllamaFailure.ModelLoadFailed);
            if (!response.IsSuccessStatusCode) throw new OllamaAIException(OllamaFailure.Unavailable);
            using var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
            if (body.RootElement.ValueKind == JsonValueKind.Object &&
                body.RootElement.TryGetProperty("message", out var message) &&
                message.ValueKind == JsonValueKind.Object &&
                message.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.String)
                return content.GetString() ?? "";
            throw new OllamaAIException(OllamaFailure.InvalidResponse);
        }
        catch (HttpRequestException) { throw new OllamaAIException(OllamaFailure.Unavailable); }
        catch (JsonException) { throw new OllamaAIException(OllamaFailure.InvalidResponse); }
    }
}
