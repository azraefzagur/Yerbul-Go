using Microsoft.AspNetCore.Mvc;
using Yerbul.Application.Services;
using Yerbul.Domain.Interfaces;
using Yerbul.Domain.Entities;
using Yerbul.Domain;
using Yerbul.Infrastructure.Data;
using Yerbul.Infrastructure.Repositories;
using Dapper;
using System.Text.Json;
using System.Linq;
using Yerbul.Web.Services;

namespace Yerbul.Web.Controllers.Api;

[ApiController]
[Route("api/[controller]")]
public class ChatController : ControllerBase
{
    private readonly IAIClient _aiClient;
    private readonly IBusinessRepository _businessRepository;
    private readonly IAIScoreRepository _aiScoreRepository;
    private readonly IDbConnectionFactory _dbFactory;
    private readonly YeriRecommendationService _recommendationService;
    private readonly YeriRadiusSearchContextStore _radiusContexts;
    private readonly YeriConversationStore _conversations;

    public ChatController(
        IAIClient aiClient, 
        IBusinessRepository businessRepository, 
        IAIScoreRepository aiScoreRepository,
        IDbConnectionFactory dbFactory,
        YeriRecommendationService recommendationService,
        YeriRadiusSearchContextStore radiusContexts,
        YeriConversationStore conversations)
    {
        _aiClient = aiClient;
        _businessRepository = businessRepository;
        _aiScoreRepository = aiScoreRepository;
        _dbFactory = dbFactory;
        _recommendationService = recommendationService;
        _radiusContexts = radiusContexts;
        _conversations = conversations;
    }

    [HttpPost]
    public async Task<IActionResult> SendMessage([FromBody] ChatRequest request, [FromServices] IUserBusinessVisitRepository visitRepository)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
            return BadRequest(new { error = "Message cannot be empty." });

        if (!IsExplicitRouteRequest(request.Message) && YeriFollowup.Parse(request.Message) is { } followup)
            return await HandleConversationAsync(request, followup.Action, followup.Index);

        // Both providers extract intent; the backend owns verified search and ordering.
        if (_aiClient is IYeriIntentClient ollama && !IsExplicitRouteRequest(request.Message))
        {
            var language = request.Language is "tr" or "en" or "ar" ? request.Language : null;
            var searchUserId = AuthenticatedUserId();
            try
            {
                if (request.ExpandToKm.HasValue)
                    return await ExpandRadiusAsync(request, searchUserId, language, request.ExpandToKm.Value);
                var expectedRadius = _radiusContexts.GetNextRadius(searchUserId, request.SearchContextToken,
                    request.UserLat, request.UserLng);
                if (expectedRadius.HasValue && IsRadiusExpansionPhrase(request.Message, expectedRadius.Value))
                    return await ExpandRadiusAsync(request, searchUserId, language, expectedRadius.Value);
                if (IsClearIntroduction(request.Message))
                {
                    _radiusContexts.Clear(searchUserId);
                    return Ok(new { action = "chat", message = await ollama.ChatAsync(request.Message, HttpContext.RequestAborted, language) });
                }
                if (IsClearUnboundFollowup(request.Message))
                {
                    _radiusContexts.Clear(searchUserId);
                    return Ok(new { action = "followup", type = "needs_search", message = Stage21Message("followup", language) });
                }
                // Client-supplied previousResultIds are not a verified server-side search context.
                var yeriIntent = await ollama.ExtractYeriIntentAsync(request.Message, HttpContext.RequestAborted);
                var clearSearch = IsClearStandaloneSearch(request.Message) || IsClearGeneralSearch(request.Message)
                    || IsBusinessDiscoveryRequest(request.Message);
                if (yeriIntent.Kind == "search" || clearSearch)
                {
                    _radiusContexts.Clear(searchUserId);
                    var explicitCategory = clearSearch ? ClearSearchCategoryTerm(request.Message) : null;
                    var categoryTerm = explicitCategory ?? yeriIntent.CategoryTerm;
                    var radiusMatch = System.Text.RegularExpressions.Regex.Match(request.Message,
                        @"(?<!\w)(\d+(?:[.,]\d+)?)\s*km\b",
                        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);
                    decimal? explicitRadius = null;
                    if (radiusMatch.Success)
                    {
                        if (!decimal.TryParse(radiusMatch.Groups[1].Value.Replace(',', '.'),
                                System.Globalization.NumberStyles.AllowDecimalPoint,
                                System.Globalization.CultureInfo.InvariantCulture, out var parsedRadius) ||
                            parsedRadius <= 0 || parsedRadius > 100)
                            return Ok(new { action = "search", message = Stage23aMessage("distanceInvalid", language), results = Array.Empty<object>(), searchReady = false });
                        explicitRadius = parsedRadius;
                    }
                    else
                    {
                        var meters = System.Text.RegularExpressions.Regex.Match(request.Message,
                            @"(?<!\w)(\d+(?:[.,]\d+)?)\s*(?:metre|meter|m)\b",
                            System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);
                        if (meters.Success && decimal.TryParse(meters.Groups[1].Value.Replace(',', '.'),
                            System.Globalization.NumberStyles.AllowDecimalPoint,
                            System.Globalization.CultureInfo.InvariantCulture, out var parsedMeters) && parsedMeters > 0 && parsedMeters <= 100000)
                            explicitRadius = parsedMeters / 1000m;
                    }
                    var proximityWords = IsExplicitProximityRequest(request.Message);
                    var explicitProximity = proximityWords || radiusMatch.Success;
                    var plainGeneralSearch = clearSearch && !explicitProximity;
                    var maxDistanceKm = explicitRadius ?? (plainGeneralSearch ? null : proximityWords ? 5m : yeriIntent.MaxDistanceKm);
                    var hasUserLocation = ValidCoordinates(request.UserLat, request.UserLng);
                    if (!hasUserLocation)
                        return Ok(new { action = "search", message = Stage23aMessage("locationRequired", language),
                            results = Array.Empty<object>(), searchReady = false, locationRequired = true });
                    if (!maxDistanceKm.HasValue)
                        maxDistanceKm = 5m;
                    var canExpand = explicitRadius is null && maxDistanceKm == 5m;
                    try
                    {
                        var userLat = request.UserLat;
                        var userLng = request.UserLng;
                        var requiredFeatures = BusinessFeatures.RequestedByMessage(request.Message);
                        var productTerm = yeriIntent.ProductTerm;
                        if (explicitCategory == "restoran" && request.Message.Contains("yemek", StringComparison.OrdinalIgnoreCase))
                            productTerm = null; // Generic meal requests are not a named menu product.
                        var budgetAmount = yeriIntent.BudgetAmount;
                        var budgetCurrency = yeriIntent.BudgetCurrency;
                        var explicitBudget = System.Text.RegularExpressions.Regex.Match(request.Message,
                            @"(?<!\w)(\d+(?:[.,]\d+)?)\s*(?:TL|TRY|₺)\b",
                            System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);
                        if (explicitBudget.Success && decimal.TryParse(explicitBudget.Groups[1].Value.Replace(',', '.'),
                            System.Globalization.NumberStyles.AllowDecimalPoint,
                            System.Globalization.CultureInfo.InvariantCulture, out var parsedBudget))
                        {
                            budgetAmount = parsedBudget;
                            budgetCurrency = "TRY";
                        }
                        var openNow = yeriIntent.OpenNow ||
                            request.Message.Contains("şu anda açık", StringComparison.OrdinalIgnoreCase) ||
                            request.Message.Contains("şimdi açık", StringComparison.OrdinalIgnoreCase);
                        if (requiredFeatures.Length > 0 && productTerm is not null &&
                            BusinessFeatures.RequestedByMessage(productTerm).Length > 0)
                            productTerm = null;
                        var query = new YeriRecommendationQuery(
                            categoryTerm, productTerm, yeriIntent.CampaignOnly,
                            userLat, userLng, userLat.HasValue ? maxDistanceKm : null,
                            budgetAmount, budgetCurrency, openNow,
                            yeriIntent.NearestFirst, searchUserId, canExpand,
                            UnverifiedCriteria: YeriFollowup.HasUnverifiedCriteria(request.Message),
                            RequiredFeatures: requiredFeatures);
                        var search = await _recommendationService.SearchAsync(query, HttpContext.RequestAborted);
                        var results = search.Results;
                        var message = search.UnsupportedBudgetCurrency
                            ? UnsupportedBudgetCurrencyMessage(language)
                            : search.Expanded
                                ? StageRadiusExpandedMessage(search.SearchedRadiusKm!.Value, results.Count > 0, language)
                                : Stage22Message(results.Count == 0 ? "empty" : "found", language);
                        // The backend owns both ordering and factual explanations.
                        if (query.UnverifiedCriteria) message += " " + YeriFollowup.CriteriaNotice(language);
                        return Ok(new
                        {
                            action = "search",
                            message,
                            results,
                            conversationToken = _conversations.Save(searchUserId,
                                query with { MaxDistanceKm = search.SearchedRadiusKm, ExpandNearby = false }, results),
                            searchReady = true,
                            showSearchFilters = false,
                            searchContextToken = (string?)null,
                            nextRadiusKm = (decimal?)null
                        });
                    }
                    catch (Exception) when (!HttpContext.RequestAborted.IsCancellationRequested)
                    {
                        return Ok(new { action = "search", message = Stage22Message("error", language), results = Array.Empty<object>(), searchReady = false, errorCode = "RECOMMENDATION_DATA_UNAVAILABLE" });
                    }
                }
                if (yeriIntent.Kind == "followup")
                {
                    if (yeriIntent.FollowupAction is "closer" or "other" or "campaign" or "farther")
                        return await HandleConversationAsync(request, yeriIntent.FollowupAction, 0);
                    if (yeriIntent.FollowupAction == "farther" || IsFartherFollowup(request.Message))
                    {
                        var nextRadius = _radiusContexts.GetNextRadius(searchUserId, request.SearchContextToken,
                            request.UserLat, request.UserLng);
                        if (nextRadius.HasValue)
                            return await ExpandRadiusAsync(request, searchUserId, language, nextRadius.Value);
                    }
                    _radiusContexts.Clear(searchUserId);
                    return Ok(new { action = "followup", type = "needs_search", message = Stage21Message("followup", language) });
                }

                _radiusContexts.Clear(searchUserId);
                var reply = await ollama.ChatAsync(request.Message, HttpContext.RequestAborted, language);
                return Ok(new { action = "chat", message = reply });
            }
            catch (OllamaAIException ex)
            {
                _radiusContexts.Clear(searchUserId);
                if (ex.Failure is OllamaFailure.IntentMalformedJson or OllamaFailure.IntentInvalidFields)
                {
                    // Only recover unmistakable standalone searches. No business result is inferred.
                    if (IsClearStandaloneSearch(request.Message))
                        return Ok(new { action = "search", message = Stage22Message("intentError", language), results = Array.Empty<object>(), searchReady = false, errorCode = ex.Failure.ToString() });
                    return Ok(new { action = "chat", message = Stage21Message("clarify", language), errorCode = ex.Failure.ToString() });
                }
                return Ok(new { action = "chat", message = OllamaErrorMessage(ex.Failure, language), errorCode = ex.Failure.ToString() });
            }
            catch (OperationCanceledException) when (!HttpContext.RequestAborted.IsCancellationRequested)
            {
                _radiusContexts.Clear(searchUserId);
                return Ok(new { action = "chat", message = OllamaErrorMessage(OllamaFailure.Unavailable, language) });
            }
        }

        var userIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                        ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value
                        ?? User.FindFirst("sub")?.Value;
        int userId = 0;
        if (!string.IsNullOrEmpty(userIdString)) int.TryParse(userIdString, out userId);

        var frequentVisits = userId > 0 ? (await visitRepository.GetFrequentVisitsAsync(userId, 50)).ToList() : new List<dynamic>();
        var visitCounts = new Dictionary<int, int>();
        foreach(var f in frequentVisits) {
             visitCounts[(int)f.BusinessId] = (int)f.VisitCount;
        }

        string msg = request.Message.ToLower();
        ChatIntent? intent = null;

        // 1. Deterministic Follow-up Commands
        if (msg == "rotayı haritada göster" || msg == "rota çiz" || msg == "rotayı göster" || msg == "haritada rotayı göster" || msg == "planı haritada göster" || msg == "rotayı aç") {
            intent = new ChatIntent { Action = "followup", FollowupParams = new FollowupParams { Action = "show_route" } };
        }
        else if (msg.Contains("durağı değiştir") || msg.Contains("duragi degistir") || msg.Contains("ikinciyi değiştir") || msg.Contains("ikinci yeri değiştir") || msg.Contains("2. durağı değiştir")) {
            int targetIndex = msg.Contains("birinci") || msg.Contains("1") ? 1 : (msg.Contains("üçüncü") || msg.Contains("3") ? 3 : 2);
            intent = new ChatIntent { Action = "followup", FollowupParams = new FollowupParams { Action = "replace_stop", TargetIndex = targetIndex } };
        }
        else if (msg.Contains("haritada göster")) {
            int targetIndex = msg.Contains("birinci") || msg.Contains("1") ? 1 : (msg.Contains("ikinci") || msg.Contains("2") ? 2 : (msg.Contains("üçüncü") || msg.Contains("3") ? 3 : 1));
            intent = new ChatIntent { Action = "followup", FollowupParams = new FollowupParams { Action = "map_focus", TargetIndex = targetIndex } };
        }
        else if (msg.Contains("detayını aç") || msg.Contains("detay")) {
            int targetIndex = msg.Contains("birinci") || msg.Contains("1") ? 1 : (msg.Contains("ikinci") || msg.Contains("2") ? 2 : (msg.Contains("üçüncü") || msg.Contains("3") ? 3 : 1));
            intent = new ChatIntent { Action = "followup", FollowupParams = new FollowupParams { Action = "open_detail", TargetIndex = targetIndex } };
        }
        else if (msg.Contains("kaydet") || msg.Contains("favori")) {
            int targetIndex = msg.Contains("birinci") || msg.Contains("1") ? 1 : (msg.Contains("ikinci") || msg.Contains("2") ? 2 : (msg.Contains("üçüncü") || msg.Contains("3") ? 3 : 1));
            intent = new ChatIntent { Action = "followup", FollowupParams = new FollowupParams { Action = "favorite", TargetIndex = targetIndex } };
        }
        else if (msg.Contains("haritada göster") || msg.Contains("haritada goster") || msg.Contains("haritada")) {
            int targetIndex = msg.Contains("birinci") || msg.Contains("1") ? 1 : (msg.Contains("ikinci") || msg.Contains("2") ? 2 : (msg.Contains("üçüncü") || msg.Contains("3") ? 3 : 1));
            intent = new ChatIntent { Action = "followup", FollowupParams = new FollowupParams { Action = "map_focus", TargetIndex = targetIndex } };
        }
        else if (msg.Contains("hangisini seçerdin") || msg.Contains("hangisini önerirsin") || msg.Contains("bana öner") || msg.Contains("ben olsam hangisine giderdim")) {
            if (request.PreviousResultIds != null && request.PreviousResultIds.Any()) {
                intent = new ChatIntent { Action = "followup", FollowupParams = new FollowupParams { Action = "compare", ComparePreference = "best" } };
            } else {
                intent = new ChatIntent { Action = "decision", SearchParams = new SearchParams { Query = request.Message, MaxDistanceKm = 5.0m } };
            }
        }
        else if (msg.Contains("en yakını hangisi") || msg.Contains("en yakını")) {
            intent = new ChatIntent { Action = "followup", FollowupParams = new FollowupParams { Action = "compare", ComparePreference = "closest" } };
        }
        else if (msg.Contains("en yüksek puanlısı hangisi") || msg.Contains("en yüksek puan") || msg.Contains("en iyi puan")) {
            intent = new ChatIntent { Action = "followup", FollowupParams = new FollowupParams { Action = "compare", ComparePreference = "highest_rated" } };
        }
        else if (msg.Contains("karşılaştır") || msg.Contains("karsilastir") || msg.Contains("hangisi") || msg.Contains("fark")) {
            intent = new ChatIntent { Action = "followup", FollowupParams = new FollowupParams { Action = "compare" } };
        }
        else if (msg.Contains("kampanyalı olanları göster") || msg.Contains("kampanya")) {
            intent = new ChatIntent { Action = "search", SearchParams = new SearchParams { Query = request.Message, PreferCampaign = true, MaxDistanceKm = 5.0m } };
        }
        else if (IsExplicitRouteRequest(request.Message) &&
                 ((msg.Contains("kafe") || msg.Contains("kahve") ? 1 : 0) +
                 (msg.Contains("restoran") || msg.Contains("yemek") ? 1 : 0) + 
                 (msg.Contains("market") || msg.Contains("alışveriş") ? 1 : 0)) >= 2) {
            
            var activities = new List<(string Cat, int Index)>();
            int idxKafe = Math.Min(msg.IndexOf("kafe") == -1 ? int.MaxValue : msg.IndexOf("kafe"), msg.IndexOf("kahve") == -1 ? int.MaxValue : msg.IndexOf("kahve"));
            if (idxKafe != int.MaxValue) activities.Add(("Kafe", idxKafe));
            
            int idxYemek = Math.Min(msg.IndexOf("restoran") == -1 ? int.MaxValue : msg.IndexOf("restoran"), msg.IndexOf("yemek") == -1 ? int.MaxValue : msg.IndexOf("yemek"));
            if (idxYemek != int.MaxValue) activities.Add(("Restoran", idxYemek));
            
            int idxMarket = Math.Min(msg.IndexOf("market") == -1 ? int.MaxValue : msg.IndexOf("market"), msg.IndexOf("alışveriş") == -1 ? int.MaxValue : msg.IndexOf("alışveriş"));
            if (idxMarket != int.MaxValue) activities.Add(("Market", idxMarket));
            
            
            
            var orderedActivities = activities.OrderBy(a => a.Index).Select(a => a.Cat).ToList();
            intent = new ChatIntent { Action = "plan", PlanParams = new PlanParams { Preferences = orderedActivities } };
        }
        else if (IsExplicitRouteRequest(request.Message) &&
                 (msg.Contains("plan yap") || msg.Contains("rota oluştur") || msg.Contains("plan oluştur") || msg.Contains("rota yap"))) {
            intent = new ChatIntent { Action = "plan", PlanParams = new PlanParams { Preferences = new List<string> { "kahve", "gezmek", "yemek" } } };
        }
        else if (msg.Contains("kafe") || msg.Contains("market") || msg.Contains("restoran") || msg.Contains("kahve") || msg.Contains("yemek") || msg.Contains("gez")) {
            bool isDecision = msg.Contains("iyi") || msg.Contains("puan") || msg.Contains("uzak olmasın") || msg.Contains("uygun") || msg.Contains("kampanya");
            intent = new ChatIntent { 
                Action = isDecision ? "decision" : "search", 
                SearchParams = new SearchParams { Query = request.Message, MaxDistanceKm = 5.0m } 
            };
            if (msg.Contains("kafe") || msg.Contains("kahve")) intent.SearchParams.Category = "Kafe";
            else if (msg.Contains("market")) intent.SearchParams.Category = "Market";
            else if (msg.Contains("restoran") || msg.Contains("yemek")) intent.SearchParams.Category = "Restoran";
            

            if (msg.Contains("iyi") || msg.Contains("puan")) intent.SearchParams.PreferHighRating = true;
            if (msg.Contains("kampanya")) intent.SearchParams.PreferCampaign = true;
        }

        // 2. AI Fallback for complex queries
        if (intent == null) {
            string rawJson = "";
            try {
                rawJson = await _aiClient.ExtractIntentAsync(request.Message);
                rawJson = rawJson.Replace("```json", "").Replace("```", "").Trim();
                if (!rawJson.StartsWith("{") && rawJson.Contains("{") && rawJson.Contains("}")) {
                    int start = rawJson.IndexOf("{");
                    int end = rawJson.LastIndexOf("}");
                    rawJson = rawJson.Substring(start, end - start + 1);
                }
                intent = JsonSerializer.Deserialize<ChatIntent>(rawJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            } catch (Exception) {
                // Parsing failed, remain null
            }
        }
        
        if (intent == null) {
            return Ok(new { action = "chat", message = "Şu anda işlemini gerçekleştiremiyorum, lütfen daha sonra tekrar dene." });
        }

        // Provider output may ask for a plan even when the user requested a single business.
        if (intent.Action == "plan" && !IsExplicitRouteRequest(request.Message))
        {
            var category = msg.Contains("kafe") || msg.Contains("kahve") ? "Kafe" :
                msg.Contains("market") ? "Market" :
                msg.Contains("restoran") || msg.Contains("yemek") ? "Restoran" : null;
            if (category == null)
                return Ok(new { action = "chat", message = "Rota istemediysen aradığın işletme türünü söyleyebilirsin." });
            intent = new ChatIntent { Action = "search", SearchParams = new SearchParams { Category = category, Query = request.Message } };
        }

        if (intent.Action is "search" or "plan" or "decision" or "discovery" &&
            !ValidCoordinates(request.UserLat, request.UserLng))
            return Ok(new { action = "search", message = Stage23aMessage("locationRequired", request.Language),
                results = Array.Empty<object>(), searchReady = false, locationRequired = true });

        try {

            if (intent.Action == "search" && intent.SearchParams != null) {
                using var conn = _dbFactory.CreateConnection();
                int? catId = null;
                if (!string.IsNullOrEmpty(intent.SearchParams.Category))
                {
                    catId = await conn.QueryFirstOrDefaultAsync<int?>("SELECT Id FROM Categories WHERE Name = @Name", new { Name = intent.SearchParams.Category });
                }
                
                var businesses = (await _businessRepository.GetAllActiveAsync(null, null, catId, null)).ToList();
                
                var activeCampaignBids = await conn.QueryAsync<int>(CampaignVisibilitySql.BusinessIdsQuery, new { Today = TurkeyClock.Today() });
                var bidSet = activeCampaignBids.ToHashSet();

                var scoredBusinesses = new List<dynamic>();
                
                bool foundAnyAttribute = false;

                foreach (var b in businesses)
                {
                    var bScore = await _aiScoreRepository.GetByBusinessIdAsync(b.Id);
                    decimal score = bScore?.OverallAIScore ?? 5m;
                    decimal baseAiScore = score;
                    
                    score += baseAiScore * 0.5m; // weight YeriAI score
                    
                    if (visitCounts.TryGetValue(b.Id, out int vCount)) {
                        bool asksForNew = msg.Contains("yeni") || msg.Contains("gitmediğim") || msg.Contains("gitmedigim") || msg.Contains("farklı") || msg.Contains("farkli");
                        if (asksForNew) {
                            score -= 10m;
                        } else {
                            score += Math.Min(vCount * 2m, 10m); // Boost up to 10 points
                        }
                    }

                    
                    if (intent.SearchParams.PreferHighRating == true && baseAiScore >= 8m) score += 2m;
                    
                    bool hasCampaign = bidSet.Contains(b.Id);
                    if (hasCampaign) {
                        score += (intent.SearchParams.PreferCampaign == true) ? 4m : 1m;
                    }

                    if (intent.SearchParams.PreferOpenNow == true && b.OpenTime.HasValue && b.CloseTime.HasValue) {
                        var time = DateTime.Now.TimeOfDay;
                        if (time >= b.OpenTime.Value && time <= b.CloseTime.Value) {
                            score += 2m;
                        }
                    }

                    if (intent.SearchParams.Attributes != null && intent.SearchParams.Attributes.Any()) {
                        foreach (var attr in intent.SearchParams.Attributes) {
                            if ((b.Description != null && b.Description.Contains(attr, StringComparison.OrdinalIgnoreCase)) || 
                                (b.Name != null && b.Name.Contains(attr, StringComparison.OrdinalIgnoreCase))) {
                                score += 3m;
                                foundAnyAttribute = true;
                            }
                        }
                    }

                    double? distance = CalculateDistance(request.UserLat, request.UserLng, b.Latitude, b.Longitude);
                    if (distance.HasValue) {
                        decimal distDec = (decimal)distance.Value;
                        if (distDec < 5m) score += (5m - distDec);
                    }

                    scoredBusinesses.Add(new {
                        Business = b,
                        Score = score,
                        AiScore = baseAiScore,
                        HasCampaign = hasCampaign,
                        Distance = distance
                    });
                }

                var topBusinesses = scoredBusinesses.OrderByDescending(x => x.Score).Take(5).ToList();

                if (topBusinesses.Any()) {
                    var enriched = new List<object>();
                    foreach(var item in topBusinesses) {
                        var b = item.Business;
                        string catName = catId.HasValue ? intent.SearchParams.Category ?? "İşletme" : "İşletme";
                        if (!catId.HasValue) {
                            catName = await conn.QueryFirstOrDefaultAsync<string>("SELECT Name FROM Categories WHERE Id = @Id", new { Id = b.CategoryId }) ?? "İşletme";
                        }

                        enriched.Add(new {
                            id = b.Id,
                            name = b.Name,
                            category = catName,
                            rating = item.AiScore,
                            hasCampaign = item.HasCampaign,
                            distance = item.Distance,
                            openTime = b.OpenTime?.ToString(@"hh\:mm"),
                            closeTime = b.CloseTime?.ToString(@"hh\:mm"),
                            coverImagePath = b.CoverImagePath,
                            address = b.Address ?? b.Description,
                            latitude = b.Latitude,
                            longitude = b.Longitude,
                            recommendationReason = visitCounts.ContainsKey(b.Id) ? "Buraya sık gidiyorsun" : "Yakın, yüksek puanlı ve isteğinle uyumlu."
                        });
                    }
                    
                    string respMsg = intent.ChatResponse ?? "İşte bulduğum sonuçlar:";
                    if (intent.SearchParams.Attributes != null && intent.SearchParams.Attributes.Any() && !foundAnyAttribute) {
                        respMsg = "Verilerimde tam istediğin özellikle ilgili bilgi bulunmadığı için yakınlık ve puanı önceliklendirdim. 🌟 İşte sana en uygun yerler:";
                    }

                    return Ok(new { action = "search", results = enriched, message = respMsg });
                } else {
                    return Ok(new { action = "chat", message = "Bu isteğe tam uyan bir yer bulamadım. Aramayı biraz genişletebilirim." });
                }
            }

            if (intent.Action == "decision" && intent.SearchParams != null) {
                using var conn = _dbFactory.CreateConnection();
                int? catId = null;
                if (!string.IsNullOrEmpty(intent.SearchParams.Category))
                {
                    catId = await conn.QueryFirstOrDefaultAsync<int?>("SELECT Id FROM Categories WHERE Name = @Name", new { Name = intent.SearchParams.Category });
                }
                
                var businesses = (await _businessRepository.GetAllActiveAsync(null, null, catId, null)).ToList();
                
                var activeCampaignBids = await conn.QueryAsync<int>(CampaignVisibilitySql.BusinessIdsQuery, new { Today = TurkeyClock.Today() });
                var bidSet = activeCampaignBids.ToHashSet();

                var scoredBusinesses = new List<dynamic>();

                foreach (var b in businesses)
                {
                    var bScore = await _aiScoreRepository.GetByBusinessIdAsync(b.Id);
                    decimal baseAiScore = bScore?.OverallAIScore ?? 5m;
                    
                    decimal score = 0m;
                    var matchReasons = new List<string>();
                    
                    if (visitCounts.TryGetValue(b.Id, out int vCount)) {
                        bool asksForNew = msg.Contains("yeni") || msg.Contains("gitmediğim") || msg.Contains("gitmedigim") || msg.Contains("farklı") || msg.Contains("farkli");
                        if (asksForNew) {
                            score -= 15m;
                        } else {
                            score += Math.Min(vCount * 4m, 20m); // max 20 points
                            matchReasons.Add("Sık Gidilen");
                        }
                    }

                    double? distance = CalculateDistance(request.UserLat, request.UserLng, b.Latitude, b.Longitude);
                    if (distance.HasValue) {
                        decimal distDec = (decimal)distance.Value;
                        if (distDec <= 2.0m) {
                            score += 40m - (distDec * 10m); // Up to 40 points for distance
                            matchReasons.Add("Çok Yakın");
                        } else if (distDec <= 5.0m) {
                            score += 20m;
                            matchReasons.Add("Yakın");
                        }
                    }

                    if (baseAiScore >= 8m) {
                        score += 30m;
                        matchReasons.Add("Yüksek Puanlı");
                    } else if (baseAiScore >= 6m) {
                        score += 15m;
                    }

                    bool hasCampaign = bidSet.Contains(b.Id);
                    if (hasCampaign) {
                        score += 15m;
                        if (intent.SearchParams.PreferCampaign == true) {
                            score += 10m; // extra bonus if explicitly requested
                        }
                        matchReasons.Add("Aktif Kampanya");
                    }

                    if (intent.SearchParams.PreferOpenNow == true && b.OpenTime.HasValue && b.CloseTime.HasValue) {
                        var time = DateTime.Now.TimeOfDay;
                        if (time >= b.OpenTime.Value && time <= b.CloseTime.Value) {
                            score += 15m;
                            matchReasons.Add("Şu An Açık");
                        }
                    }
                    
                    if (score > 100m) score = 100m; // Normalize max 100

                    if (score > 0) {
                        scoredBusinesses.Add(new {
                            Business = b,
                            Score = Math.Round(score),
                            AiScore = baseAiScore,
                            HasCampaign = hasCampaign,
                            Distance = distance,
                            MatchReasons = matchReasons
                        });
                    }
                }

                var topBusinesses = scoredBusinesses.OrderByDescending(x => x.Score).Take(3).ToList();

                if (topBusinesses.Any()) {
                    var enriched = new List<object>();
                    foreach(var item in topBusinesses) {
                        var b = item.Business;
                        string catName = catId.HasValue ? intent.SearchParams.Category ?? "İşletme" : "İşletme";
                        if (!catId.HasValue) {
                            catName = await conn.QueryFirstOrDefaultAsync<string>("SELECT Name FROM Categories WHERE Id = @Id", new { Id = b.CategoryId }) ?? "İşletme";
                        }
                        enriched.Add(new {
                            id = b.Id,
                            name = b.Name,
                            category = catName,
                            rating = item.AiScore,
                            hasCampaign = item.HasCampaign,
                            distance = item.Distance,
                            openTime = b.OpenTime?.ToString(@"hh\:mm"),
                            closeTime = b.CloseTime?.ToString(@"hh\:mm"),
                            coverImagePath = b.CoverImagePath,
                            address = b.Address ?? b.Description,
                            latitude = b.Latitude,
                            longitude = b.Longitude,
                            decisionScore = item.Score,
                            matchReasons = item.MatchReasons
                        });
                    }

                    var winner = enriched.First();
                    var alternatives = enriched.Skip(1).ToList();

                    string explanation = "Yakınlığı, yüksek puanı ve isteğine uygunluğu nedeniyle bunu öneriyorum.";
                    var firstItem = topBusinesses.First();
                    if (intent.SearchParams.PricePreference == "affordable") {
                        explanation = "Fiyat verisi olmadığı için aktif kampanyaları avantaj olarak değerlendirdim.";
                    } else if (firstItem.MatchReasons.Contains("Aktif Kampanya") && firstItem.MatchReasons.Contains("Çok Yakın")) {
                        explanation = "Hem çok yakın hem de aktif kampanyası olduğu için en mantıklı tercih.";
                    } else if (firstItem.MatchReasons.Contains("Yüksek Puanlı") && firstItem.MatchReasons.Contains("Çok Yakın")) {
                        explanation = "Yakınlığı ve yüksek puanı ile tam aradığın gibi.";
                    } else if (firstItem.MatchReasons.Contains("Aktif Kampanya")) {
                        explanation = "Benzer seçenekler arasında aktif kampanyası olduğu için öne çıkıyor.";
                    }

                    return Ok(new { 
                        action = "decision", 
                        winner = winner,
                        alternatives = alternatives, 
                        message = explanation 
                    });
                }
                
                return Ok(new { action = "chat", message = "Kriterlerine tamamen uyan bir yer bulamadım, biraz daha esnek olabilir misin?" });
            }

            else if (intent.Action == "plan" && intent.PlanParams != null) {
                var planStops = new List<YeriRecommendation>();
                var usedBusinessIds = new HashSet<int>();
                
                int index = 0;
                var prefs = intent.PlanParams.Preferences ?? new List<string>();
                foreach(var pref in prefs) {
                    if (index >= 4) break; // max 4 stops
                    
                    string prefLower = pref.ToLower();
                    string expectedCatName = "";
                    
                    if (prefLower.Contains("coffee") || prefLower.Contains("kafe") || prefLower.Contains("kahve")) expectedCatName = "Kafe";
                    else if (prefLower.Contains("food") || prefLower.Contains("yemek") || prefLower.Contains("restoran") || prefLower.Contains("restaurant")) expectedCatName = "Restoran";
                    else if (prefLower.Contains("shopping") || prefLower.Contains("market") || prefLower.Contains("alışveriş")) expectedCatName = "Market";
                    
                    if (!string.IsNullOrEmpty(expectedCatName)) {
                        var search = await _recommendationService.SearchAsync(new YeriRecommendationQuery(
                            expectedCatName, null, false,
                            request.UserLat, request.UserLng,
                            25m, null, null, false, false, userId,
                            ExcludedIds: usedBusinessIds.ToArray()), HttpContext.RequestAborted);
                        var best = search.Results.FirstOrDefault(b => ValidCoordinates(b.Latitude, b.Longitude));
                        if (best is not null) {
                            usedBusinessIds.Add(best.Id);
                            planStops.Add(best);
                            index++;
                        }
                    }
                }
                
                if (planStops.Any()) {
                    string respMsg = "Sana küçük bir plan hazırladım.";
                    if (planStops.Count < prefs.Count) {
                        respMsg = "Bu planın tamamını mevcut verilerimle oluşturamadım ama sana uygun duraklar hazırladım.";
                    }
                    var planQuery = new YeriRecommendationQuery(null, null, false,
                        request.UserLat, request.UserLng,
                        25m, null, null, false, false, userId);
                    return Ok(new { action = "plan", results = planStops, message = respMsg,
                        conversationToken = _conversations.Save(userId, planQuery, planStops) });
                } else {
                    return Ok(new { action = "chat", message = "Maalesef bu kriterlere uygun bir rota oluşturamadım. Farklı bir şey denemeye ne dersin?" });
                }
            }
            else if (intent.Action == "discovery") {
                using var conn = _dbFactory.CreateConnection();
                var allBusinesses = (await _businessRepository.GetAllActiveAsync(null, null, null, null)).ToList();
                var activeCampaignBids = (await conn.QueryAsync<int>(CampaignVisibilitySql.BusinessIdsQuery, new { Today = TurkeyClock.Today() })).ToHashSet();
                
                var topCafe = allBusinesses.Where(b => b.CategoryId == 2).OrderBy(b => CalculateDistance(request.UserLat, request.UserLng, b.Latitude, b.Longitude) ?? 10).FirstOrDefault();
                var topRestaurant = allBusinesses.Where(b => b.CategoryId == 1).OrderByDescending(b => activeCampaignBids.Contains(b.Id) ? 1 : 0).ThenBy(b => CalculateDistance(request.UserLat, request.UserLng, b.Latitude, b.Longitude) ?? 10).FirstOrDefault();
                var topCampaign = allBusinesses.Where(b => activeCampaignBids.Contains(b.Id) && b.Id != topCafe?.Id && b.Id != topRestaurant?.Id).FirstOrDefault();
                
                var discoveryResults = new List<object>();
                var discoveryIds = new List<int>();

                if (topCafe != null) {
                    discoveryResults.Add(new { id = topCafe.Id, name = topCafe.Name, category = "Kafe", icon = "☕", distance = CalculateDistance(request.UserLat, request.UserLng, topCafe.Latitude, topCafe.Longitude) });
                    discoveryIds.Add(topCafe.Id);
                }
                if (topRestaurant != null) {
                    discoveryResults.Add(new { id = topRestaurant.Id, name = topRestaurant.Name, category = "Yemek", icon = "🍽️", distance = CalculateDistance(request.UserLat, request.UserLng, topRestaurant.Latitude, topRestaurant.Longitude) });
                    discoveryIds.Add(topRestaurant.Id);
                }
                if (topCampaign != null) {
                    discoveryResults.Add(new { id = topCampaign.Id, name = topCampaign.Name, category = "Fırsat", icon = "🎟️", distance = CalculateDistance(request.UserLat, request.UserLng, topCampaign.Latitude, topCampaign.Longitude) });
                    discoveryIds.Add(topCampaign.Id);
                }
                
                if (discoveryResults.Any()) {
                    return Ok(new { action = "discovery", results = discoveryResults, ids = discoveryIds, message = "✨ Yeri bugün senin için seçti" });
                } else {
                    return Ok(new { action = "chat", message = "Şu anda önerebileceğim yeni bir yer bulamadım." });
                }
            }
            else if (intent.Action == "followup" && intent.FollowupParams != null) {
                if (intent.FollowupParams.Action == "map_focus") {
                    return Ok(new { action = "followup", type = "map_focus", targetIndex = intent.FollowupParams.TargetIndex });
                }
                if (intent.FollowupParams.Action == "open_detail") {
                    return Ok(new { action = "followup", type = "open_detail", targetIndex = intent.FollowupParams.TargetIndex });
                }
                if (intent.FollowupParams.Action == "favorite") {
                    return Ok(new { action = "followup", type = "favorite", targetIndex = intent.FollowupParams.TargetIndex });
                }
                if (intent.FollowupParams.Action == "compare") {
                    if (request.PreviousResultIds != null && request.PreviousResultIds.Any()) {
                        using var conn = _dbFactory.CreateConnection();
                        var query = "SELECT * FROM Businesses WHERE Id IN @Ids";
                        var prevBusinesses = (await conn.QueryAsync<Business>(query, new { Ids = request.PreviousResultIds.Take(3).ToList() })).ToList();
                        
                        var compResults = new List<dynamic>();
                        var activeCampaignBids = (await conn.QueryAsync<int>(CampaignVisibilitySql.BusinessIdsQuery, new { Today = TurkeyClock.Today() })).ToHashSet();
                        
                        foreach(var b in prevBusinesses) {
                            var bScore = await _aiScoreRepository.GetByBusinessIdAsync(b.Id);
                            decimal rating = bScore?.OverallAIScore ?? 5m;
                            bool hasCamp = activeCampaignBids.Contains(b.Id);
                            double? distance = CalculateDistance(request.UserLat, request.UserLng, b.Latitude, b.Longitude);
                            string catName = await conn.QueryFirstOrDefaultAsync<string>("SELECT Name FROM Categories WHERE Id = @Id", new { Id = b.CategoryId }) ?? "İşletme";
                            
                            compResults.Add(new {
                                id = b.Id,
                                name = b.Name,
                                category = catName,
                                rating = rating,
                                hasCampaign = hasCamp,
                                distance = distance,
                                coverImagePath = b.CoverImagePath,
                                openTime = b.OpenTime?.ToString(@"hh\:mm"),
                                closeTime = b.CloseTime?.ToString(@"hh\:mm")
                            });
                        }
                        
                        if (compResults.Any()) {
                            var pref = intent.FollowupParams.ComparePreference ?? "best";
                            var winner = compResults.First();
                            
                            if (pref == "closest") {
                                winner = compResults.OrderBy(x => x.distance).First();
                            } else if (pref == "highest_rated") {
                                winner = compResults.OrderByDescending(x => x.rating).First();
                            } else if (pref == "campaign") {
                                winner = compResults.OrderByDescending(x => x.hasCampaign ? 1 : 0).First();
                            } else {
                                winner = compResults.OrderByDescending(x => {
                                    decimal score = 0;
                                    score += (x.rating / 10m) * 4m;
                                    decimal dist = x.distance == null ? 10m : (decimal)x.distance;
                                    score += Math.Max(0m, 4m - dist); 
                                    if (x.hasCampaign) score += 2m;
                                    return score;
                                }).First();
                            }
                            
                            return Ok(new { 
                                action = "compare", 
                                results = compResults, 
                                winnerId = winner.id, 
                                message = $"Bu kriterlere göre {winner.name} en uygun seçenek gibi görünüyor!" 
                            });
                        }
                    }
                    
                    return Ok(new { action = "chat", message = "Karşılaştırmak için öncelikle bir arama yapmalıyız." });
                }
                
                // Keep original logic for other cases if necessary
                if (intent.FollowupParams.Action == "show_route") {
                    return Ok(new { action = "show_route", message = "Rotanı haritada gösteriyorum." });
                }

                if (request.PreviousResultIds == null || !request.PreviousResultIds.Any()) {
                    return Ok(new { action = "chat", message = "Önce birkaç yer bulalım, sonra karşılaştırabilirim." });
                }
                int targetIndex = intent.FollowupParams.TargetIndex - 1;
                if (targetIndex < 0 || targetIndex >= request.PreviousResultIds.Count) targetIndex = 0;
                int targetBusinessId = request.PreviousResultIds[targetIndex];
                
                if (intent.FollowupParams.Action == "favorite") {
                    return Ok(new { action = "favorite", businessId = targetBusinessId, message = "Senin için kaydettim!" });
                }
                else if (intent.FollowupParams.Action == "recommend") {
                    var bestId = request.PreviousResultIds.First();
                    decimal bestScore = -1;
                    
                    using var conn = _dbFactory.CreateConnection();
                    var activeCampaignBids = (await conn.QueryAsync<int>(CampaignVisibilitySql.BusinessIdsQuery, new { Today = TurkeyClock.Today() })).ToHashSet();

                    foreach(var bid in request.PreviousResultIds) {
                        var bScore = await _aiScoreRepository.GetByBusinessIdAsync(bid);
                        decimal score = bScore?.OverallAIScore ?? 0;
                        if (activeCampaignBids.Contains(bid)) score += 5; 
                        if (score > bestScore) {
                            bestScore = score;
                            bestId = bid;
                        }
                    }

                    var bestBusiness = await _businessRepository.GetByIdAsync(bestId);
                    if (bestBusiness != null) {
                        var prompt = $"Kullanıcıya '{bestBusiness.Name}' adlı işletmeyi öner. Çok kısa, samimi ve doğal bir cümle kur.";
                        var chatRes = await _aiClient.ChatAsync(prompt);
                        return Ok(new { action = "chat", message = chatRes });
                    }
                }
                else if (intent.FollowupParams.Action == "replace_stop") {
                    var allBusinesses = (await _businessRepository.GetAllActiveAsync(null, null, null, null)).ToList();
                    var targetBusiness = allBusinesses.FirstOrDefault(b => b.Id == targetBusinessId);
                    if (targetBusiness != null) {
                        var candidates = allBusinesses.Where(b => b.CategoryId == targetBusiness.CategoryId && !request.PreviousResultIds.Contains(b.Id)).ToList();
                        if (candidates.Any()) {
                            var alt = candidates.First();
                            using var conn = _dbFactory.CreateConnection();
                            var activeCampaignBids = (await conn.QueryAsync<int>(CampaignVisibilitySql.BusinessIdsQuery, new { Today = TurkeyClock.Today() })).ToHashSet();
                            
                            string catName = await conn.QueryFirstOrDefaultAsync<string>("SELECT Name FROM Categories WHERE Id = @Id", new { Id = alt.CategoryId }) ?? "İşletme";
                            
                            var newStop = new {
                                id = alt.Id,
                                name = alt.Name,
                                category = catName,
                                hasCampaign = activeCampaignBids.Contains(alt.Id),
                                openTime = alt.OpenTime?.ToString(@"hh\:mm"),
                                closeTime = alt.CloseTime?.ToString(@"hh\:mm"),
                                coverImagePath = alt.CoverImagePath,
                                address = alt.Address ?? alt.Description,
                                latitude = alt.Latitude,
                                longitude = alt.Longitude,
                                recommendationReason = "Alternatif olarak seçtim."
                            };
                            return Ok(new { action = "replace_stop", targetIndex = targetIndex, newStop = newStop, message = "Durağı değiştirdim!" });
                        }
                    }
                    return Ok(new { action = "chat", message = "Bu durak için farklı bir uygun seçenek bulamadım." });
                }
                else if (intent.FollowupParams.Action == "compare") {
                    var compareIds = request.PreviousResultIds.Take(3).ToList();
                    
                    var allBusinesses = (await _businessRepository.GetAllActiveAsync(null, null, null, null)).ToList();
                    using var conn = _dbFactory.CreateConnection();
                    var activeCampaignBids = (await conn.QueryAsync<int>(CampaignVisibilitySql.BusinessIdsQuery, new { Today = TurkeyClock.Today() })).ToHashSet();
                    
                    var compResults = new List<dynamic>();
                    foreach(var bid in compareIds) {
                        var b = allBusinesses.FirstOrDefault(x => x.Id == bid);
                        if (b == null) continue;
                        
                        var bScore = await _aiScoreRepository.GetByBusinessIdAsync(bid);
                        decimal rating = bScore?.OverallAIScore ?? 5m;
                        bool hasCamp = activeCampaignBids.Contains(bid);
                        
                        double? distance = CalculateDistance(request.UserLat, request.UserLng, b.Latitude, b.Longitude);
                        string catName = await conn.QueryFirstOrDefaultAsync<string>("SELECT Name FROM Categories WHERE Id = @Id", new { Id = b.CategoryId }) ?? "İşletme";
                        
                        compResults.Add(new {
                            id = b.Id,
                            name = b.Name,
                            category = catName,
                            rating = rating,
                            hasCampaign = hasCamp,
                            distance = distance,
                            coverImagePath = b.CoverImagePath,
                            openTime = b.OpenTime?.ToString(@"hh\:mm"),
                            closeTime = b.CloseTime?.ToString(@"hh\:mm")
                        });
                    }
                    
                    if (!compResults.Any()) {
                        return Ok(new { action = "chat", message = "Karşılaştıracak yeterli işletme bulamadım." });
                    }
                    
                    var pref = intent.FollowupParams.ComparePreference ?? "best";
                    var winner = compResults.First();
                    
                    if (pref == "closest") {
                        winner = compResults.OrderBy(x => x.distance).First();
                    } else if (pref == "highest_rated") {
                        winner = compResults.OrderByDescending(x => x.rating).First();
                    } else { // "best" or "campaign"
                        winner = compResults.OrderByDescending(x => {
                            decimal score = 0;
                            // 40% rating (max ~10 => 4 points)
                            score += (x.rating / 10m) * 4m;
                            // 40% distance (closer is better, max ~5km => assume <1km is great)
                            decimal dist = x.distance == null ? 10m : (decimal)x.distance;
                            score += Math.Max(0m, 4m - dist); 
                            // 20% campaign (max 2 points)
                            if (x.hasCampaign) score += 2m;
                            return score;
                        }).First();
                    }
                    
                    string respMsg = intent.ChatResponse ?? "İşte karşılaştırma tablosu. Bence en uygunu " + winner.name + "!";
                    return Ok(new { action = "compare", results = compResults, winnerId = winner.id, message = respMsg });
                }
            }

            return Ok(new { action = "chat", message = intent.ChatResponse ?? "Harika!" });
        } catch (Exception ex) {
            Console.WriteLine(ex.ToString());
            return Ok(new { action = "chat", message = "ERROR: " + ex.ToString() });
        }
    }

    private int AuthenticatedUserId()
    {
        if (User.Identity?.IsAuthenticated != true) return 0;
        var value = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                    ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value
                    ?? User.FindFirst("sub")?.Value;
        return int.TryParse(value, out var userId) && userId > 0 ? userId : 0;
    }

    private async Task<IActionResult> HandleConversationAsync(ChatRequest request, string action, int index)
    {
        var language = request.Language;
        string text(string tr, string en, string ar) => language == "en" ? en : language == "ar" ? ar : tr;
        var userId = AuthenticatedUserId();
        var context = _conversations.Get(userId, request.ConversationToken);
        if (context is null)
            return Ok(new { action = "followup", type = "needs_search", message = Stage21Message("followup", language) });

        // Revalidate visibility: an approval may have been revoked since the search.
        if (action is "map_focus" or "open_detail" or "favorite")
        {
            if (index < 0 || index >= context.Results.Count)
                return Ok(new { action = "chat", message = text("Sonuçlarda bu sırada bir işletme yok.", "There is no business at that position.", "لا يوجد مكان بهذا الترتيب.") });
            var result = context.Results[index];
            var business = await _businessRepository.GetByIdAsync(result.Id);
            if (business is null || !business.IsActive || !business.IsApproved)
                return Ok(new { action = "chat", message = text("Bu işletme artık yayında değil. Yeniden arayalım.", "This business is no longer available. Please search again.", "هذا المكان لم يعد متاحاً. ابحث مجدداً.") });
            if (action == "map_focus" && !ValidCoordinates(business.Latitude, business.Longitude))
                return Ok(new { action = "chat", message = text("Bu işletmenin doğrulanmış harita konumu yok.", "This business has no verified map location.", "لا يوجد موقع مؤكد لهذا المكان.") });
            return Ok(new { action, businessId = result.Id, business = result,
                message = action == "favorite"
                    ? text("İşletmeyi kaydediyorum.", "Saving the business.", "جارٍ حفظ المكان.")
                    : text("Seçtiğin işletmeyi açıyorum.", "Opening your selected business.", "جارٍ فتح المكان المختار.") });
        }

        if (!ValidCoordinates(request.UserLat, request.UserLng))
            return Ok(new { action = "search", message = Stage23aMessage("locationRequired", language),
                results = Array.Empty<object>(), searchReady = false, locationRequired = true });
        var query = context.Query with {
            UserLat = request.UserLat,
            UserLng = request.UserLng,
            MaxDistanceKm = context.Query.MaxDistanceKm,
            ExpandNearby = false
        };
        if (action is "closer" or "farther")
        {
            query = query with { NearestFirst = true };
            if (action == "farther")
                query = query with { MaxDistanceKm = Math.Min((query.MaxDistanceKm ?? 5m) + 5m, 100m) };
        }
        if (action is "campaign" or "all") query = query with { CampaignOnly = action == "campaign" };
        if (action == "other") query = query with {
            ExcludedIds = (query.ExcludedIds ?? Array.Empty<int>()).Concat(context.Results.Select(r => r.Id)).Distinct().ToArray()
        };
        if (action == "compare")
        {
            var visible = new List<YeriRecommendation>();
            foreach (var result in context.Results)
            {
                var business = await _businessRepository.GetByIdAsync(result.Id);
                if (business is { IsActive: true, IsApproved: true }) visible.Add(result);
            }
            var sameLocation = query.UserLat == context.Query.UserLat && query.UserLng == context.Query.UserLng;
            if (visible.Count == 0)
                return Ok(new { action = "chat", message = text("Önceki sonuçlar artık yayında değil. Yeniden arayalım.",
                    "The previous results are no longer available. Please search again.", "النتائج السابقة لم تعد متاحة. ابحث مجدداً.") });
            var nearestRequested = System.Text.RegularExpressions.Regex.IsMatch(request.Message,
                "en yakın|en yakını|closest|nearest|الأقرب", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (nearestRequested)
            {
                if (!sameLocation)
                    return Ok(new { action = "chat", message = text("En yakını karşılaştırmak için güncel konumunla yeniden ara.",
                        "Search again with your current location to compare the nearest places.", "ابحث مجدداً بموقعك الحالي لمقارنة أقرب الأماكن.") });
                visible = visible.Where(r => r.DistanceKm.HasValue).OrderBy(r => r.DistanceKm).ToList();
                if (visible.Count == 0)
                    return Ok(new { action = "chat", message = text("Bu sonuçlarda doğrulanmış mesafe yok.",
                        "These results have no verified distances.", "لا توجد مسافات مؤكدة لهذه النتائج.") });
            }
            var message = string.Join("\n", visible.Select((r, i) =>
                $"{i + 1}. {r.Name}" +
                (sameLocation && r.DistanceKm.HasValue ? $" — {r.DistanceKm.Value.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)} km" : "") +
                (r.MatchedProductPrice.HasValue ? $" — {r.MatchedProductPrice} TRY" : "") +
                (r.ScoreBreakdown is { Total: { } score } ? $" — Model B: {score:0.#}/100" :
                    $" — {text("Veri kapsamı", "Data coverage", "تغطية البيانات")}: %{r.ScoreBreakdown?.CoveragePercent ?? 0}")));
            return Ok(new { action = "chat", message = message + "\n" +
                (nearestRequested
                    ? text("Liste doğrulanmış mesafeye göre sıralandı.", "Ordered by verified distance.", "مرتبة حسب المسافة المؤكدة.")
                    : text("Liste önceki aramanın Model B sırasındadır. Eksik veride kesin puan verilmez.",
                        "This is the Model B order from your search. Missing data does not produce a definitive score.",
                        "هذا ترتيب نموذج B من بحثك. لا تُعطى درجة نهائية عند نقص البيانات.")) });
        }
        var search = await _recommendationService.SearchAsync(query, HttpContext.RequestAborted);
        var responseMessage = Stage22Message(search.Results.Count == 0 ? "empty" : "found", language);
        if (query.UnverifiedCriteria) responseMessage += " " + YeriFollowup.CriteriaNotice(language);
        return Ok(new { action = "search", message = responseMessage, results = search.Results,
            searchReady = true, showSearchFilters = false,
            conversationToken = _conversations.Save(userId, query, search.Results) });
    }

    private async Task<IActionResult> ExpandRadiusAsync(ChatRequest request, int userId, string? language, decimal nextRadiusKm)
    {
        if (!ValidCoordinates(request.UserLat, request.UserLng) ||
            !_radiusContexts.TryConsume(userId, request.SearchContextToken, nextRadiusKm,
                request.UserLat, request.UserLng, out var context) || context is null)
            return Ok(new { action = "followup", message = StageRadiusContextMessage(language), results = Array.Empty<object>() });

        try
        {
            var search = await _recommendationService.SearchAsync(new YeriRecommendationQuery(
                context.CategoryTerm, context.ProductTerm, context.CampaignOnly,
                context.UserLat, context.UserLng, nextRadiusKm,
                context.BudgetAmount, context.BudgetCurrency, context.OpenNow,
                false, userId), HttpContext.RequestAborted);
            var results = search.Results;
            string? searchContextToken = null;
            decimal? followingRadiusKm = null;
            if (results.Count == 0 && nextRadiusKm < 25m)
            {
                searchContextToken = _radiusContexts.Save(userId,
                    context.CategoryTerm, context.ProductTerm, context.CampaignOnly,
                    context.BudgetAmount, context.BudgetCurrency, context.OpenNow,
                    context.UserLat, context.UserLng, nextRadiusKm);
                followingRadiusKm = nextRadiusKm + 5m;
            }
            var message = search.UnsupportedBudgetCurrency
                ? UnsupportedBudgetCurrencyMessage(language)
                : results.Count == 0
                    ? StageRadiusMessage(nextRadiusKm, followingRadiusKm, language)
                    : StageRadiusFoundMessage(nextRadiusKm, language);
            return Ok(new
            {
                action = "search", message, results, searchReady = true,
                showSearchFilters = false, searchContextToken,
                nextRadiusKm = followingRadiusKm
            });
        }
        catch (Exception) when (!HttpContext.RequestAborted.IsCancellationRequested)
        {
            return Ok(new { action = "search", message = Stage22Message("error", language),
                results = Array.Empty<object>(), searchReady = false, errorCode = "RECOMMENDATION_DATA_UNAVAILABLE" });
        }
    }

    private static bool IsClearGeneralSearch(string message) =>
        System.Text.RegularExpressions.Regex.IsMatch(message.Trim().ToLower(new System.Globalization.CultureInfo("tr-TR")),
            @"^(?:kafe|kafeler|kafeleri|market|marketler|marketleri|restoran|restoranlar|restoranları)\s+(?:bul|ara|öner|göster)(?:\s+lütfen)?[.!?]?$",
            System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    private static string? ClearSearchCategoryTerm(string message)
    {
        var text = message.ToLower(new System.Globalization.CultureInfo("tr-TR"));
        if (text.Contains("kafe") || text.Contains("kahve")) return "kafe";
        if (text.Contains("market")) return "market";
        if (text.Contains("eczane")) return "eczane";
        if (text.Contains("restoran") || text.Contains("yemek") || text.Contains("lokanta")) return "restoran";
        return null;
    }

    private static bool IsBusinessDiscoveryRequest(string message)
    {
        var text = message.Trim().ToLower(new System.Globalization.CultureInfo("tr-TR"));
        var hasCategory = text.Contains("kafe") || text.Contains("kahve") || text.Contains("market") ||
            text.Contains("eczane") || text.Contains("restoran") || text.Contains("lokanta") || text.Contains("yemek") ||
            text.Contains("işletme") || text.Contains("mekân") || text.Contains("mekan") || text.Contains("yer");
        var asksForPlace = text.Contains("öner") || text.Contains("göster") || text.Contains("bul") ||
            text.Contains("nerede") || text.Contains("var mı");
        return hasCategory && asksForPlace;
    }

    private static bool IsFartherFollowup(string message) =>
        System.Text.RegularExpressions.Regex.IsMatch(message.Trim().ToLower(new System.Globalization.CultureInfo("tr-TR")),
            @"^(?:daha uzağa bak|biraz daha uzağa bak|search farther|look farther|ابحث أبعد|ابحث في نطاق أوسع)[.!?؟]?$",
            System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    private static bool IsExplicitRouteRequest(string message)
    {
        var text = message.Trim().ToLower(new System.Globalization.CultureInfo("tr-TR"));
        return System.Text.RegularExpressions.Regex.IsMatch(text,
            @"\b(?:rota(?:yı|sı|ya|nı)?|plan(?:ı)?|route|itinerary)\b|(?:önce|first)\b.*\b(?:sonra|then)\b|(?:مسار|خطة|أولا).*(?:ثم|بعدها)?",
            System.Text.RegularExpressions.RegexOptions.CultureInvariant);
    }

    private static bool IsRadiusExpansionPhrase(string message, decimal radiusKm)
    {
        if (IsFartherFollowup(message)) return true;
        var text = message.Trim().TrimEnd('.', '!', '?', '؟').Trim();
        var radius = radiusKm.ToString("0", System.Globalization.CultureInfo.InvariantCulture);
        return string.Equals(text, $"{radius} km'ye kadar ara", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(text, $"Search up to {radius} km", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(text, $"ابحث حتى {radius} كم", StringComparison.Ordinal);
    }

    private static bool IsClearStandaloneSearch(string message) =>
        System.Text.RegularExpressions.Regex.IsMatch(message.Trim().ToLower(new System.Globalization.CultureInfo("tr-TR")),
            @"^(?:(?:yakınımda|yakınımdaki|yakınlarda|indirimli|bir)\s+){0,3}(?:kafe|restoran|market)\s+(?:bul|ara|öner)(?:\s+lütfen)?[.!?]?$",
            System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    private static bool ValidCoordinates(decimal? lat, decimal? lng) =>
        lat is >= -90 and <= 90 && lng is >= -180 and <= 180;

    private static bool IsExplicitProximityRequest(string message)
    {
        var text = message.Trim().ToLowerInvariant();
        return text.Contains("yakınımda") || text.Contains("yakınımdaki") ||
            text.Contains("yakınlarda") || text.Contains("yakındaki") ||
            text.Contains("en yakın") || text.Contains("yakın market") ||
            text.Contains("yakın kafe") || text.Contains("yakın restoran") ||
            text.Contains("near me") || text.Contains("nearby") ||
            text.Contains(" near ") ||
            text.Contains("nearest") || text.Contains("closest") ||
            text.Contains("بالقرب") || text.Contains("الأقرب") || text.Contains("قريب");
    }

    private static bool IsClearUnboundFollowup(string message) =>
        System.Text.RegularExpressions.Regex.IsMatch(message.Trim().ToLower(new System.Globalization.CultureInfo("tr-TR")),
            @"^(?:daha yakın olanlar|başka yer göster|kampanyalıları göster|show closer ones|show other places|show ones with offers|اعرض أماكن أقرب|اعرض أماكن أخرى|اعرض الأماكن ذات العروض)[.!?؟]?$",
            System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    private static bool IsClearIntroduction(string message)
    {
        var text = message.Trim().ToLowerInvariant();
        return System.Text.RegularExpressions.Regex.IsMatch(text,
            @"^(?:kendini tanıt(?:ır mısın)?|introduce yourself|عرّف عن نفسك|عرف عن نفسك)[.!?؟]?$",
            System.Text.RegularExpressions.RegexOptions.CultureInvariant);
    }

    [HttpGet("insight")]
    public async Task<IActionResult> GetInsight([FromQuery] string? lat, [FromQuery] string? lng)
    {
        if (string.IsNullOrEmpty(lat) || string.IsNullOrEmpty(lng)) return NoContent();
        
        if (!decimal.TryParse(lat, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal latDec) ||
            !decimal.TryParse(lng, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal lngDec)) 
        {
            return NoContent();
        }

        using var conn = _dbFactory.CreateConnection();
        var allBusinesses = (await _businessRepository.GetAllActiveAsync(null, null, null, null)).ToList();
        var activeCampaignBids = (await conn.QueryAsync<int>(CampaignVisibilitySql.BusinessIdsQuery, new { Today = TurkeyClock.Today() })).ToHashSet();

        var distances = new List<dynamic>();
        foreach(var b in allBusinesses) {
            double? dist = CalculateDistance(latDec, lngDec, b.Latitude, b.Longitude);
            if (dist != null) {
                var bScore = await _aiScoreRepository.GetByBusinessIdAsync(b.Id);
                decimal rating = bScore?.OverallAIScore ?? 0m;
                distances.Add(new { Business = b, Distance = dist.Value, Rating = rating, HasCampaign = activeCampaignBids.Contains(b.Id) });
            }
        }

        if (!distances.Any()) return NoContent();

        // Priority 1: Campaign Nearby (< 2km)
        var campaignNearby = distances.Where(d => d.HasCampaign && d.Distance < 2.0).OrderBy(d => d.Distance).ToList();
        if (campaignNearby.Any()) {
            return Ok(new {
                type = "campaign",
                text = $"Yakınında fırsat var. 2 km içinde aktif kampanya sunan {campaignNearby.Count} yer buldum.",
                actionText = "Kampanyaları Gör",
                actionType = "campaigns"
            });
        }

        // Priority 2: High-Rated Nearby (< 1km, Score >= 8.5)
        var highRated = distances.Where(d => d.Rating >= 8.5m && d.Distance < 1.0).OrderByDescending(d => d.Rating).FirstOrDefault();
        if (highRated != null) {
            return Ok(new {
                type = "high_rated",
                text = $"{Math.Round(highRated.Distance * 1000)} m yakınında {highRated.Rating.ToString("0.0")} YeriAI puanlı {highRated.Business.Name} var.",
                actionText = "Haritada Göster",
                actionType = "map_focus",
                businessId = highRated.Business.Id
            });
        }

        // Priority 3: Very Close Place (< 0.5km)
        var veryClose = distances.Where(d => d.Distance < 0.5).OrderBy(d => d.Distance).FirstOrDefault();
        if (veryClose != null) {
            string catName = await conn.QueryFirstOrDefaultAsync<string>("SELECT Name FROM Categories WHERE Id = @Id", new { Id = veryClose.Business.CategoryId }) ?? "yer";
            return Ok(new {
                type = "close",
                text = $"Çok yakınında bir seçenek var. {Math.Round(veryClose.Distance * 1000)} m uzaklıkta bir {catName.ToLower()} buldum.",
                actionText = "Detay",
                actionType = "detail",
                businessId = veryClose.Business.Id
            });
        }

        // Priority 4: Category Discovery (< 2km, > 2 places in same category)
        var nearby = distances.Where(d => d.Distance < 2.0).ToList();
        var catGroup = nearby.GroupBy(d => d.Business.CategoryId).Where(g => g.Count() >= 2).OrderByDescending(g => g.Count()).FirstOrDefault();
        if (catGroup != null) {
            string catName = await conn.QueryFirstOrDefaultAsync<string>("SELECT Name FROM Categories WHERE Id = @Id", new { Id = catGroup.Key }) ?? "yer";
            return Ok(new {
                type = "category_discovery",
                text = $"Yakınında keşfedebileceğin {catGroup.Count()} {catName.ToLower()} var.",
                actionText = "Keşfet",
                actionType = "category_search",
                categoryName = catName
            });
        }

        return NoContent();
    }

    private double? CalculateDistance(decimal? lat1, decimal? lon1, decimal? lat2, decimal? lon2)
    {
        if (lat1 == null || lon1 == null || lat2 == null || lon2 == null) return null;
        var R = 6371d; 
        var dLat = (double)(lat2.Value - lat1.Value) * Math.PI / 180d;
        var dLon = (double)(lon2.Value - lon1.Value) * Math.PI / 180d;
        var a = Math.Sin(dLat / 2d) * Math.Sin(dLat / 2d) +
                Math.Cos((double)lat1.Value * Math.PI / 180d) * Math.Cos((double)lat2.Value * Math.PI / 180d) *
                Math.Sin(dLon / 2d) * Math.Sin(dLon / 2d);
        var c = 2d * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1d - a));
        return Math.Round(R * c, 2);
    }

    private static string OllamaErrorMessage(OllamaFailure failure, string? language) => (failure, language) switch
    {
        (OllamaFailure.ModelMissing, "en") => "Yeri's local model is unavailable. Please check that qwen3:4b is installed.",
        (OllamaFailure.ModelMissing, "ar") => "نموذج Yeri المحلي غير متاح. يرجى التحقق من تثبيت qwen3:4b.",
        (OllamaFailure.ModelMissing, _) => "Yeri'nin yerel modeli bulunamadı. qwen3:4b kurulumunu kontrol et.",
        (OllamaFailure.ModelLoadFailed, "en") => "Yeri's local model could not start. Please check Ollama and try again.",
        (OllamaFailure.ModelLoadFailed, "ar") => "تعذر تشغيل نموذج Yeri المحلي. يرجى التحقق من Ollama والمحاولة مجددًا.",
        (OllamaFailure.ModelLoadFailed, _) => "Yeri'nin yerel modeli başlatılamadı. Ollama'yı kontrol edip tekrar dene.",
        (OllamaFailure.InvalidResponse or OllamaFailure.EmptyContent or OllamaFailure.RequestRejected, "en") => "Yeri could not process the response. Please try again.",
        (OllamaFailure.InvalidResponse or OllamaFailure.EmptyContent or OllamaFailure.RequestRejected, "ar") => "تعذّر على يري معالجة الرد. يرجى المحاولة مجددًا.",
        (OllamaFailure.InvalidResponse or OllamaFailure.EmptyContent or OllamaFailure.RequestRejected, _) => "Yeri yanıtı işleyemedi. Lütfen tekrar dene.",
        (_, "en") => "Yeri cannot reach the local Ollama service or it took too long. Please check Ollama and try again.",
        (_, "ar") => "تعذر على Yeri الاتصال بخدمة Ollama المحلية أو استغرقت الاستجابة وقتًا طويلاً. يرجى التحقق منها والمحاولة مجددًا.",
        _ => "Yeri yerel Ollama servisine ulaşamadı veya yanıt çok uzun sürdü. Ollama'yı kontrol edip tekrar dene."
    };

    private static string Stage21Message(string kind, string? language) => (kind, language) switch
    {
        ("search", "en") => "I understand what you're looking for. Verified business search is coming soon.",
        ("search", "ar") => "فهمت ما تبحث عنه. البحث في الأنشطة التجارية الموثقة سيتوفر قريبًا.",
        ("search", _) => "Ne aradığını anladım. Doğrulanmış işletme araması yakında hazır olacak.",
        ("followup", "en") => "I don't have verified results from an earlier search to refine yet.",
        ("followup", "ar") => "ليس لديّ نتائج بحث سابقة موثّقة يمكنني تعديلها بعد.",
        ("followup", _) => "Henüz düzenleyebileceğim doğrulanmış önceki arama sonucu yok.",
        ("clarify", "en") => "I didn't quite understand. Could you say that another way?",
        ("clarify", "ar") => "لم أفهم طلبك تمامًا. هل يمكنك صياغته بطريقة أخرى؟",
        _ => "Tam anlayamadım. Başka bir şekilde söyler misin?"
    };

    private static string Stage22Message(string kind, string? language, bool limited = false)
    {
        var message = (kind, language) switch
        {
            ("found", "en") => "Here are matching businesses I found.",
            ("found", "ar") => "هذه أنشطة تجارية مطابقة وجدتها.",
            ("found", _) => "Eşleşen işletmeler buldum.",
            ("empty", "en") => "I couldn't find a verified business matching that search.",
            ("empty", "ar") => "لم أجد نشاطًا تجاريًا موثّقًا يطابق بحثك.",
            ("empty", _) => "Bu aramaya uyan doğrulanmış işletme bulamadım.",
            ("needTerm", "en") => "What kind of business or product are you looking for?",
            ("needTerm", "ar") => "ما نوع النشاط التجاري أو المنتج الذي تبحث عنه؟",
            ("needTerm", _) => "Hangi işletme türünü veya ürünü arıyorsun?",
            ("intentError", "en") => "I couldn't process that search. Could you try saying it another way?",
            ("intentError", "ar") => "تعذّر عليّ فهم هذا البحث. هل يمكنك صياغته بطريقة أخرى؟",
            ("intentError", _) => "Bu aramayı işleyemedim. Başka bir şekilde söyler misin?",
            ("error", "en") => "I can't access business data right now. Please try again later.",
            ("error", "ar") => "لا أستطيع الوصول إلى بيانات الأنشطة التجارية الآن. يرجى المحاولة لاحقًا.",
            _ => "İşletme verilerine şu anda ulaşamıyorum. Daha sonra tekrar dener misin?"
        };
        if (!limited || kind is not ("found" or "empty")) return message;
        return message + (language switch
        {
            "en" => " Budget and open-now conditions are not verified yet.",
            "ar" => " لم أتحقق بعد من شروط الميزانية أو حالة الفتح الآن.",
            _ => " Bütçe ve şu an açık olma koşulları henüz doğrulanmadı."
        });
    }

    private static string UnsupportedBudgetCurrencyMessage(string? language) => language switch
    {
        "en" => "I can verify listed prices in TRY only. Please give a budget in TRY.",
        "ar" => "يمكنني التحقق من الأسعار المدرجة بالليرة التركية فقط. يُرجى تحديد ميزانية بالليرة التركية.",
        _ => "Listelenen fiyatları yalnızca TL olarak doğrulayabiliyorum. Lütfen bütçeni TL cinsinden belirt."
    };

    private static string Stage23aMessage(string kind, string? language) => (kind, language) switch
    {
        ("locationRequired", "en") => "I need your location to search for businesses. Allow browser location access and try again.",
        ("locationRequired", "ar") => "أحتاج إلى موقعك للبحث عن الأنشطة التجارية. اسمح للمتصفح بالوصول إلى الموقع ثم حاول مجددًا.",
        ("locationRequired", _) => "İşletme aramak için konumuna ihtiyacım var. Tarayıcı konum iznini açıp tekrar dene.",
        ("locationEmpty", "en") => "I couldn't find a matching business with verified coordinates in that area.",
        ("locationEmpty", "ar") => "لم أجد نشاطًا تجاريًا مطابقًا بإحداثيات موثوقة في هذه المنطقة.",
        ("locationEmpty", _) => "Bu bölgede doğrulanmış koordinatları olan eşleşen bir işletme bulamadım.",
        ("distanceInvalid", "en") => "I couldn't use that distance limit. Please enter a distance between 0 and 100 km.",
        ("distanceInvalid", "ar") => "تعذّر استخدام حد المسافة. يُرجى إدخال مسافة أكبر من صفر ولا تتجاوز 100 كم.",
        ("distanceInvalid", _) => "Bu mesafe sınırını kullanamadım. Lütfen 0 ile 100 km arasında bir mesafe yaz.",
        _ => "İsteğini işleyemedim."
    };

    private static string StageRadiusMessage(decimal radiusKm, decimal? nextRadiusKm, string? language)
    {
        if (nextRadiusKm.HasValue)
            return language switch
            {
                "en" => $"I couldn't find a matching business within {radiusKm} km. Should I search up to {nextRadiusKm} km?",
                "ar" => $"لم أجد نشاطًا تجاريًا مطابقًا ضمن {radiusKm} كم. هل أبحث حتى {nextRadiusKm} كم؟",
                _ => $"{radiusKm} km içinde aramana uygun bir işletme bulamadım. {nextRadiusKm} km'ye kadar aramamı ister misin?"
            };
        return language switch
        {
            "en" => $"I couldn't find a matching business within {radiusKm} km." +
                    (radiusKm >= 25m ? " This search has reached its maximum radius." : ""),
            "ar" => $"لم أجد نشاطًا تجاريًا مطابقًا ضمن {radiusKm} كم." +
                    (radiusKm >= 25m ? " وصل هذا البحث إلى أقصى مسافة له." : ""),
            _ => $"{radiusKm} km içinde aramana uygun bir işletme bulamadım." +
                 (radiusKm >= 25m ? " Bu arama en geniş mesafe sınırına ulaştı." : "")
        };
    }

    private static string StageRadiusFoundMessage(decimal radiusKm, string? language) => language switch
    {
        "en" => $"I found matching businesses within {radiusKm} km.",
        "ar" => $"وجدت أنشطة تجارية مطابقة ضمن {radiusKm} كم.",
        _ => $"{radiusKm} km içinde eşleşen işletmeler buldum."
    };

    private static string StageRadiusExpandedMessage(decimal radiusKm, bool found, string? language) => language switch
    {
        "en" => $"Nothing matched within 5 km, so I expanded the search to {radiusKm} km. " +
                (found ? "Here are the matching businesses." : "I still couldn't find a matching business."),
        "ar" => $"لم أجد نتائج مطابقة ضمن 5 كم، لذا وسّعت البحث إلى {radiusKm} كم. " +
                (found ? "إليك الأنشطة التجارية المطابقة." : "لم أجد نشاطًا تجاريًا مطابقًا بعد."),
        _ => $"5 km içinde uygun işletme bulamadım; aramayı {radiusKm} km'ye genişlettim. " +
             (found ? "Eşleşen işletmeler burada." : "Bu alanda da uygun işletme bulamadım.")
    };

    private static string StageRadiusContextMessage(string? language) => language switch
    {
        "en" => "That nearby search is no longer available. Please start a new search with your current location.",
        "ar" => "لم يعد هذا البحث القريب متاحًا. يُرجى بدء بحث جديد باستخدام موقعك الحالي.",
        _ => "Bu yakınlık araması artık geçerli değil. Güncel konumunla yeni bir arama başlat."
    };

    private static string StageRadiusUnverifiedMessage(string? language) => language switch
    {
        "en" => "Budget and open-now conditions are not verified yet.",
        "ar" => "لم أتحقق بعد من شروط الميزانية أو حالة الفتح الآن.",
        _ => "Bütçe ve şu an açık olma koşulları henüz doğrulanmadı."
    };
}

public class ChatRequest
{
    public string? ConversationToken { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? Language { get; set; }
    public List<int>? PreviousResultIds { get; set; }
    public decimal? UserLat { get; set; }
    public decimal? UserLng { get; set; }
    public string? SearchContextToken { get; set; }
    public decimal? ExpandToKm { get; set; }
}

public class ChatIntent {
    public string? Action { get; set; }
    public SearchParams? SearchParams { get; set; }
    public PlanParams? PlanParams { get; set; }
    public FollowupParams? FollowupParams { get; set; }
    public string? ChatResponse { get; set; }
}

public class SearchParams {
    public string? Category { get; set; }
    public string? Query { get; set; }
    public decimal? MaxDistanceKm { get; set; }
    public bool? PreferHighRating { get; set; }
    public bool? PreferOpenNow { get; set; }
    public bool? PreferCampaign { get; set; }
    public string? PricePreference { get; set; }
    public List<string>? Attributes { get; set; }
}

public class PlanParams {
    public int? DurationHours { get; set; }
    public string? City { get; set; }
    public List<string>? Preferences { get; set; }
    public bool? PreferAffordable { get; set; }
    public bool? PreferNearby { get; set; }
}

public class FollowupParams {
    public string? Action { get; set; }
    public int TargetIndex { get; set; }
    public string? ComparePreference { get; set; }
}
