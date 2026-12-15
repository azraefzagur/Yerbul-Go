using System.Net;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Yerbul.Application.Services;
using Yerbul.Domain.Entities;
using Yerbul.Domain;
using Yerbul.Domain.Interfaces;
using Yerbul.Infrastructure.Repositories;
using Yerbul.Web.Controllers.Api;
using Yerbul.Web.Services;
using Yerbul.Infrastructure.Data;
using Dapper;

if (args.Contains("--live"))
{
    var configuration = new ConfigurationBuilder()
        .AddJsonFile(Path.GetFullPath("Yerbul.Web/appsettings.json"))
        .AddEnvironmentVariables().Build();
    var factory = new DbConnectionFactory(configuration.GetConnectionString("DefaultConnection")!);
    using (var connection = factory.CreateConnection())
    {
        var activeCampaignIds = await connection.QueryAsync<int>(CampaignVisibilitySql.BusinessIdsQuery,
            new { Today = TurkeyClock.Today() });
        var publicCampaigns = await connection.QueryAsync<PublicCampaignDto>(PublicCampaignData.Select,
            new { Today = TurkeyClock.Today() });
        Console.WriteLine($"LIVE public campaign query succeeded: {publicCampaigns.Count()} campaigns, {activeCampaignIds.Count()} businesses.");
    }
    await new UserBusinessVisitRepository(factory).GetFrequentVisitsAsync(0);
    var service = new YeriRecommendationService(new YeriRecommendationRepository(factory),
        new ProfileRepository(factory), new UserBusinessVisitRepository(factory),
        new YeriRankingService(new SmartRecommendationScoringService()));
    var result = await service.SearchAsync(new YeriRecommendationQuery("kafe", null, false,
        null, null, null, null, null, false, false, 0), default);
    foreach (var business in result.Results)
        Console.WriteLine($"LIVE business={business.Id} coverage={business.ScoreBreakdown!.CoveragePercent} score={business.ScoreBreakdown.Total?.ToString() ?? "unknown"}");
    Console.WriteLine($"LIVE SQL and ranking succeeded: {result.Results.Count} results.");
    return;
}

await RankingChecks.Run();

static void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
    Console.WriteLine("PASS " + message);
}
static JsonElement Json(IActionResult result) =>
    JsonSerializer.SerializeToElement(((OkObjectResult)result).Value,
        new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

var cache = new MemoryCache(new MemoryCacheOptions());
var store = new YeriConversationStore(cache);
var rows = new List<YeriRecommendation> {
    new() { Id = 19, Name = "Cafe A", CategoryId = 2, Latitude = 39, Longitude = 32, DistanceKm = 1 },
    new() { Id = 24, Name = "Cafe B", CategoryId = 2, DistanceKm = 2 }
};
var repo = Stub<IYeriRecommendationRepository>.Make((_, _) =>
    Task.FromResult<IReadOnlyList<YeriRecommendation>>(rows));
var profiles = Stub<IProfileRepository>.Make((_, _) => Task.FromResult<Profile?>(null));
var visits = Stub<IUserBusinessVisitRepository>.Make((_, _) => Task.FromResult<IEnumerable<dynamic>>(Array.Empty<dynamic>()));
bool visible = true;
var businesses = Stub<IBusinessRepository>.Make((_, args) =>
    Task.FromResult<Business?>(new Business { Id = (int)args![0]!, IsActive = visible, IsApproved = true,
        Latitude = (int)args[0]! == 19 ? 39 : null, Longitude = (int)args[0]! == 19 ? 32 : null }));
var intentHandler = new IntentHandler();
var ai = new OllamaAIClient(new HttpClient(intentHandler) { BaseAddress = new Uri("http://test/") },
    new ConfigurationBuilder().Build());
var controller = new ChatController(ai, businesses, null!, null!,
    new YeriRecommendationService(repo, profiles, visits, new YeriRankingService(new SmartRecommendationScoringService())), new YeriRadiusSearchContextStore(cache), store);
controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
async Task<JsonElement> Send(string message, string? token = null, List<int>? forgedIds = null) =>
    Json(await controller.SendMessage(new ChatRequest { Message = message, Language = "en",
        ConversationToken = token, PreviousResultIds = forgedIds, UserLat = 39, UserLng = 32 }, visits));

var withoutLocation = Json(await controller.SendMessage(new ChatRequest {
    Message = "Nearby market", Language = "en"
}, visits));
Check(withoutLocation.GetProperty("locationRequired").GetBoolean() &&
    withoutLocation.GetProperty("results").GetArrayLength() == 0,
    "Nearby request without coordinates cannot silently return general results");
var genericWithoutLocation = Json(await controller.SendMessage(new ChatRequest {
    Message = "Find a cafe", Language = "en"
}, visits));
Check(genericWithoutLocation.GetProperty("locationRequired").GetBoolean(),
    "Generic business search also requires location");
var routeWithoutLocation = Json(await controller.SendMessage(new ChatRequest {
    Message = "Önce kafe sonra market için rota oluştur", Language = "en"
}, visits));
Check(routeWithoutLocation.GetProperty("locationRequired").GetBoolean(),
    "Route planning also requires location");

var first = await Send("Find a quiet cafe");
Check(JsonDocument.Parse(intentHandler.LastBody!).RootElement.GetProperty("keep_alive").GetInt64() == -1,
    "Ollama chat sends numeric keep_alive instead of an invalid string");
Check(first.GetProperty("results").GetArrayLength() == 2, "Verified search returns candidates");
Check(first.GetProperty("message").GetString()!.Contains("not verified"), "Unverified qualities are explicitly disclosed");
Check(!first.GetProperty("message").GetString()!.Contains("[list]"), "No generated list placeholder");
var token = first.GetProperty("conversationToken").GetString()!;
Check(store.Get(77, token) is null, "Conversation token cannot cross accounts");
Check(store.Get(0, new string('A', 64)) is null, "Forged token is rejected");
var map = await Send("Show the first one on the map", token, new() { 999 });
Check(map.GetProperty("businessId").GetInt32() == 19, "Map action uses server order, ignoring forged result IDs");
var detail = await Send("İkinciyi aç", token);
Check(detail.GetProperty("businessId").GetInt32() == 24, "Turkish second-result detail command");
var favorite = await Send("Save the first one", token);
Check(favorite.GetProperty("action").GetString() == "favorite" &&
    favorite.GetProperty("business").GetProperty("name").GetString() == "Cafe A", "Favorite receives actual business data");
var noCoordinates = await Send("Show the second one on the map", token);
Check(noCoordinates.GetProperty("action").GetString() == "chat", "Missing coordinates do not trigger map action");
var outOfRange = await Send("Show the fifth one on the map", token);
Check(outOfRange.GetProperty("action").GetString() == "chat", "Missing ordinal does not silently select the first result");
var missing = await Send("Show the first one on the map", null, new() { 19 });
Check(missing.GetProperty("type").GetString() == "needs_search", "Result IDs alone cannot establish conversation");
var comparison = await Send("Compare them", token);
Check(comparison.GetProperty("message").GetString()!.Contains("Cafe B"), "Comparison uses previous results");
var closer = Json(await controller.SendMessage(new ChatRequest {
    Message = "Show closer ones", Language = "en", ConversationToken = token
}, visits));
Check(closer.GetProperty("locationRequired").GetBoolean(), "Distance followup asks for location instead of guessing");
var otherWithoutLocation = Json(await controller.SendMessage(new ChatRequest {
    Message = "Show other places", Language = "en", ConversationToken = token
}, visits));
Check(otherWithoutLocation.GetProperty("locationRequired").GetBoolean(),
    "Followup search cannot fall back to location-free results");
var other = await Send("Show other places", token);
Check(other.GetProperty("results").GetArrayLength() == 0, "Other places excludes already displayed businesses");
visible = false;
var removed = await Send("Show the first one on the map", token);
Check(removed.GetProperty("action").GetString() == "chat", "Unpublished business cannot be opened from stale context");
visible = true;
rows[0].DistanceKm = 3;
rows[0].LowestMenuPrice = 50;
rows[1].DistanceKm = 1;
rows[1].LowestMenuPrice = 150;
var budgetToken = store.Save(0, new YeriRecommendationQuery("cafe", null, false, 39, 32, 5,
    100, "TRY", false, false, 0), rows);
var budgetFollowup = Json(await controller.SendMessage(new ChatRequest {
    Message = "Daha yakın olanlar", ConversationToken = budgetToken, UserLat = 39, UserLng = 32
}, visits));
Check(budgetFollowup.GetProperty("results").GetArrayLength() == 1 &&
    budgetFollowup.GetProperty("results")[0].GetProperty("id").GetInt32() == 19,
    "Closer followup preserves budget instead of choosing a closer over-budget business");
var unrestrictedToken = store.Save(0, new YeriRecommendationQuery("cafe", null, false, 39, 32, 5,
    null, null, false, false, 0), rows);
var nearest = Json(await controller.SendMessage(new ChatRequest {
    Message = "Show closer ones", ConversationToken = unrestrictedToken, UserLat = 39, UserLng = 32
}, visits));
Check(nearest.GetProperty("results")[0].GetProperty("id").GetInt32() == 24, "Closer followup actually reorders by distance");

var gemini = new GeminiAIClient(new HttpClient(new GeminiIntentHandler()),
    new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> {
        ["GeminiSettings:ApiKey"] = "test-only"
    }).Build(), NullLogger<GeminiAIClient>.Instance);
var geminiController = new ChatController(gemini, businesses, null!, null!,
    new YeriRecommendationService(repo, profiles, visits, new YeriRankingService(new SmartRecommendationScoringService())), new YeriRadiusSearchContextStore(cache), store) {
    ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
};
var geminiSearch = Json(await geminiController.SendMessage(new ChatRequest {
    Message = "Find a cafe", Language = "en", UserLat = 39, UserLng = 32
}, visits));
Check(geminiSearch.GetProperty("results").GetArrayLength() == 2 &&
    geminiSearch.GetProperty("conversationToken").GetString()!.Length == 64,
    "Gemini uses the same verified search and conversation pipeline");
var plan = await Send("Önce kafe sonra market için rota oluştur");
Check(plan.GetProperty("action").GetString() == "plan" &&
    plan.GetProperty("results")[0].GetProperty("scoreBreakdown").GetProperty("criteria").GetArrayLength() == 4,
    "Route stop selection uses the shared four-criterion ranking");
var planDetail = await Send("İlkini aç", plan.GetProperty("conversationToken").GetString());
Check(planDetail.GetProperty("businessId").GetInt32() == plan.GetProperty("results")[0].GetProperty("id").GetInt32(),
    "Ranked route results remain usable by conversation followups");
Check(YeriFollowup.Parse("اعرض الثاني على الخريطة") == ("map_focus", 1), "Arabic ordinal map command");
Check(YeriFollowup.Parse("Kafe bul") is null, "Standalone search is not swallowed by followups");
Check(OllamaAIClient.ParseYeriIntent("""{"kind":"search","categoryTerm":"cafe","openNow":true}""").OpenNow,
    "Shared provider intent contract preserves filters");
var changedAmenities = BusinessFeatures.Merge(null, new Dictionary<string, bool?> {
    ["wifi"] = true, ["sockets"] = true, ["outdoor"] = null,
    ["accessible"] = false, ["pets"] = null, ["vegan"] = null
});
Check(BusinessFeatures.HasAll(changedAmenities, ["wifi", "sockets"]) &&
    !BusinessFeatures.HasAll(null, ["wifi"]) &&
    !BusinessFeatures.HasAll(changedAmenities, ["wifi", "outdoor"]),
    "Feature filters require explicit true values for every requested feature");
Check(BusinessFeatures.RequestedByMessage("Wi-Fi ve priz olan kafe").SequenceEqual(["wifi", "sockets"]),
    "Combined feature request retains both mandatory filters");
rows[0].Amenities = changedAmenities;
rows[1].Amenities = "{}";
var featureSearch = await new YeriRecommendationService(repo, profiles, visits,
    new YeriRankingService(new SmartRecommendationScoringService())).SearchAsync(
        new YeriRecommendationQuery("cafe", null, false, 39, 32, null, null, null,
            false, false, 0, RequiredFeatures: ["wifi", "sockets"]), default);
Check(featureSearch.Results.Count == 1 && featureSearch.Results[0].Id == 19 &&
      featureSearch.Results[0].MatchedFeatures!.SequenceEqual(["wifi", "sockets"]),
    "Yeri applies all mandatory features before ranking");
var distanceCampaign = new PublicCampaignDto { Latitude = 39, Longitude = 32 };
PublicCampaignData.SetDistances([distanceCampaign], null, null);
Check(distanceCampaign.Distance is null, "Campaign distance is absent without user coordinates");
PublicCampaignData.SetDistances([distanceCampaign], 39, 32);
Check(distanceCampaign.DistanceKm == 0, "Campaign distance is calculated from real coordinates");
var routingHandler = new RoutingHandler();
var routingClient = new HttpClient(routingHandler);
var routingFactory = Stub<IHttpClientFactory>.Make((_, _) => routingClient);
var disabledRouting = new OsrmRoutingProvider(routingFactory, new ConfigurationBuilder().Build());
Check(!(await disabledRouting.GetDrivingRouteAsync([new(39, 32), new(40, 33)], default)).Available,
    "Routing remains optional when provider is not configured");
var enabledRouting = new OsrmRoutingProvider(routingFactory, new ConfigurationBuilder()
    .AddInMemoryCollection(new Dictionary<string, string?> { ["Routing:OsrmBaseUrl"] = "https://routing.test" }).Build());
var routePreview = await enabledRouting.GetDrivingRouteAsync([new(39, 32), new(40, 33)], default);
Check(routePreview.Available && routePreview.DistanceMeters == 1200 &&
      routePreview.DurationSeconds == 240 && routingHandler.LastUrl!.Contains("/route/v1/driving/32,39;33,40"),
    "Routing adapter preserves stop order and uses provider distance and duration");
try {
    OllamaAIClient.ParseYeriIntent("""{"kind":"search","inventedRating":10}""");
    throw new Exception("Invalid provider field accepted");
} catch (OllamaAIException) { Console.WriteLine("PASS Invalid provider fields rejected"); }

var warmupHandler = new WarmupHandler();
var warmupClient = new HttpClient(warmupHandler) { BaseAddress = new Uri("http://test/") };
var clientFactory = Stub<IHttpClientFactory>.Make((_, _) => warmupClient);
var modelStatus = new YeriModelStatus();
var warmupService = new YeriModelWarmupService(clientFactory, new ConfigurationBuilder().Build(),
    modelStatus, NullLogger<YeriModelWarmupService>.Instance);
await warmupService.StartAsync(default);
for (var attempt = 0; attempt < 100 && modelStatus.State != "ready"; attempt++)
    await Task.Delay(10);
await warmupService.StopAsync(default);
Check(modelStatus.State == "ready" && warmupHandler.LastBody is not null,
    "Ollama model becomes ready after background warmup");
using (var payload = JsonDocument.Parse(warmupHandler.LastBody!))
    Check(payload.RootElement.GetProperty("keep_alive").GetInt64() == -1 &&
          payload.RootElement.GetProperty("prompt").GetString() == "",
        "Warmup sends an empty prompt and numeric keep_alive");

public class Stub<T> : DispatchProxy where T : class
{
    public Func<MethodInfo?, object?[]?, object?> Handler = null!;
    public static T Make(Func<MethodInfo?, object?[]?, object?> handler) {
        var proxy = Create<T, Stub<T>>();
        ((Stub<T>)(object)proxy).Handler = handler;
        return proxy;
    }
    protected override object? Invoke(MethodInfo? method, object?[]? args) => Handler(method, args);
}
public class IntentHandler : HttpMessageHandler
{
    public string? LastBody { get; private set; }
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) {
        LastBody = await request.Content!.ReadAsStringAsync(cancellationToken);
        return new HttpResponseMessage(HttpStatusCode.OK) {
            Content = new StringContent(JsonSerializer.Serialize(new {
                message = new { content = """{"kind":"search","categoryTerm":"cafe"}""" }
            }), Encoding.UTF8, "application/json")
        };
    }
}
public class WarmupHandler : HttpMessageHandler
{
    public string? LastBody { get; private set; }
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) {
        LastBody = await request.Content!.ReadAsStringAsync(cancellationToken);
        return new HttpResponseMessage(HttpStatusCode.OK) {
            Content = new StringContent("{\"done\":true}", Encoding.UTF8, "application/json")
        };
    }
}
public class RoutingHandler : HttpMessageHandler
{
    public string? LastUrl { get; private set; }
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        LastUrl = request.RequestUri?.ToString();
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) {
            Content = new StringContent("""{"code":"Ok","routes":[{"distance":1200,"duration":240,"geometry":{"coordinates":[[32,39],[33,40]]}}]}""",
                Encoding.UTF8, "application/json")
        });
    }
}
public class GeminiIntentHandler : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) {
            Content = new StringContent(JsonSerializer.Serialize(new {
                candidates = new[] { new { content = new { parts = new[] {
                    new { text = """{"kind":"search","categoryTerm":"cafe"}""" }
                } } } }
            }), Encoding.UTF8, "application/json")
        });
}
