using Microsoft.AspNetCore.Mvc;
using Yerbul.Application.Services;
using Yerbul.Domain.Interfaces;
using Yerbul.Domain.Entities;
using Yerbul.Infrastructure.Data;
using Dapper;
using System.Text.Json;
using System.Linq;

namespace Yerbul.Web.Controllers.Api;

[ApiController]
[Route("api/[controller]")]
public class ChatController : ControllerBase
{
    private readonly IAIClient _aiClient;
    private readonly IBusinessRepository _businessRepository;
    private readonly IAIScoreRepository _aiScoreRepository;
    private readonly IDbConnectionFactory _dbFactory;

    public ChatController(
        IAIClient aiClient, 
        IBusinessRepository businessRepository, 
        IAIScoreRepository aiScoreRepository,
        IDbConnectionFactory dbFactory)
    {
        _aiClient = aiClient;
        _businessRepository = businessRepository;
        _aiScoreRepository = aiScoreRepository;
        _dbFactory = dbFactory;
    }

    [HttpPost]
    public async Task<IActionResult> SendMessage([FromBody] ChatRequest request, [FromServices] IUserBusinessVisitRepository visitRepository)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
            return BadRequest(new { error = "Message cannot be empty." });

        // Stage 2.1: classify only; verified recommendations will be connected later.
        if (_aiClient is OllamaAIClient ollama)
        {
            var language = request.Language is "tr" or "en" or "ar" ? request.Language : null;
            try
            {
                // Client-supplied previousResultIds are not a verified server-side search context.
                var yeriIntent = await ollama.ExtractYeriIntentAsync(request.Message, HttpContext.RequestAborted);
                if (yeriIntent.Kind == "search")
                    return Ok(new { action = "search", message = Stage21Message("search", language), results = Array.Empty<object>(), searchReady = false });
                if (yeriIntent.Kind == "followup")
                    return Ok(new { action = "followup", type = "needs_search", message = Stage21Message("followup", language) });

                var reply = await ollama.ChatAsync(request.Message, HttpContext.RequestAborted, language);
                return Ok(new { action = "chat", message = reply });
            }
            catch (OllamaAIException ex)
            {
                if (ex.Failure == OllamaFailure.InvalidResponse)
                    return Ok(new { action = "chat", message = Stage21Message("clarify", language) });
                return Ok(new { action = "chat", message = OllamaErrorMessage(ex.Failure, language) });
            }
            catch (OperationCanceledException) when (!HttpContext.RequestAborted.IsCancellationRequested)
            {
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
        else if ((msg.Contains("kafe") || msg.Contains("kahve") ? 1 : 0) + 
                 (msg.Contains("restoran") || msg.Contains("yemek") ? 1 : 0) + 
                 (msg.Contains("market") || msg.Contains("alışveriş") ? 1 : 0) + 
                 (msg.Contains("kafe") ? 1 : 0) >= 2) {
            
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
        else if (msg.Contains("plan yap") || msg.Contains("rota oluştur") || msg.Contains("plan oluştur")) {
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

        try {

            if (intent.Action == "search" && intent.SearchParams != null) {
                using var conn = _dbFactory.CreateConnection();
                int? catId = null;
                if (!string.IsNullOrEmpty(intent.SearchParams.Category))
                {
                    catId = await conn.QueryFirstOrDefaultAsync<int?>("SELECT Id FROM Categories WHERE Name = @Name", new { Name = intent.SearchParams.Category });
                }
                
                var businesses = (await _businessRepository.GetAllActiveAsync(null, null, catId, null)).ToList();
                
                var activeCampaignBids = await conn.QueryAsync<int>("SELECT BusinessId FROM Campaigns WHERE CAST(EndDate AS DATE) >= CAST(GETDATE() AS DATE) AND Status = 'published'");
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
                
                var activeCampaignBids = await conn.QueryAsync<int>("SELECT BusinessId FROM Campaigns WHERE CAST(EndDate AS DATE) >= CAST(GETDATE() AS DATE) AND Status = 'published'");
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
                using var conn = _dbFactory.CreateConnection();
                var activeCampaignBids = (await conn.QueryAsync<int>("SELECT BusinessId FROM Campaigns WHERE CAST(EndDate AS DATE) >= CAST(GETDATE() AS DATE) AND Status = 'published'")).ToHashSet();
                var allBusinesses = (await _businessRepository.GetAllActiveAsync(null, null, null, null)).ToList();
                
                var planStops = new List<object>();
                var usedBusinessIds = new HashSet<int>();
                
                int index = 0;
                var prefs = intent.PlanParams.Preferences ?? new List<string>();
                foreach(var pref in prefs) {
                    if (index >= 4) break; // max 4 stops
                    
                    string prefLower = pref.ToLower();
                    int? mappedCatId = null;
                    string expectedCatName = "";
                    
                    if (prefLower.Contains("coffee") || prefLower.Contains("kafe") || prefLower.Contains("kahve")) { mappedCatId = 2; expectedCatName = "Kafe"; }
                    else if (prefLower.Contains("food") || prefLower.Contains("yemek") || prefLower.Contains("restoran") || prefLower.Contains("restaurant")) { mappedCatId = 1; expectedCatName = "Restoran"; }
                    else if (prefLower.Contains("shopping") || prefLower.Contains("market") || prefLower.Contains("alışveriş")) { mappedCatId = 7; expectedCatName = "Market"; }
                    
                    else if (prefLower.Contains("sightseeing") || prefLower.Contains("gezmek")) {
                        // Attempt fallback to Kafe or Restoran for sightseeing since we have no tourist spots in DB
                        mappedCatId = index % 2 == 0 ? 2 : 1; 
                        expectedCatName = mappedCatId == 2 ? "Kafe" : "Restoran";
                    }
                    
                    if (mappedCatId.HasValue) {
                        var candidates = allBusinesses.Where(b => b.CategoryId == mappedCatId.Value && !usedBusinessIds.Contains(b.Id)).ToList();
                        if (candidates.Any()) {
                            var best = candidates.OrderByDescending(b => {
                                decimal score = 5m;
                                if (activeCampaignBids.Contains(b.Id)) score += 3m;
                                return score;
                            }).First();
                            
                            usedBusinessIds.Add(best.Id);
                            
                            planStops.Add(new {
                                id = best.Id,
                                name = best.Name,
                                category = expectedCatName,
                                hasCampaign = activeCampaignBids.Contains(best.Id),
                                openTime = best.OpenTime?.ToString(@"hh\:mm"),
                                closeTime = best.CloseTime?.ToString(@"hh\:mm"),
                                coverImagePath = best.CoverImagePath,
                                address = best.Address ?? best.Description,
                                latitude = best.Latitude,
                                longitude = best.Longitude,
                                recommendationReason = $"Rota için harika bir {expectedCatName.ToLower()} durağı."
                            });
                            index++;
                        }
                    }
                }
                
                if (planStops.Any()) {
                    string respMsg = "Sana küçük bir plan hazırladım. Durakları yakınlık ve YeriAI puanlarına göre seçtim.";
                    if (planStops.Count < prefs.Count) {
                        respMsg = "Bu planın tamamını mevcut verilerimle oluşturamadım ama sana uygun duraklar hazırladım.";
                    }
                    return Ok(new { action = "plan", results = planStops, message = respMsg });
                } else {
                    return Ok(new { action = "chat", message = "Maalesef bu kriterlere uygun bir rota oluşturamadım. Farklı bir şey denemeye ne dersin?" });
                }
            }
            else if (intent.Action == "discovery") {
                using var conn = _dbFactory.CreateConnection();
                var allBusinesses = (await _businessRepository.GetAllActiveAsync(null, null, null, null)).ToList();
                var activeCampaignBids = (await conn.QueryAsync<int>("SELECT BusinessId FROM Campaigns WHERE CAST(EndDate AS DATE) >= CAST(GETDATE() AS DATE) AND Status = 'published'")).ToHashSet();
                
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
                        var activeCampaignBids = (await conn.QueryAsync<int>("SELECT BusinessId FROM Campaigns WHERE CAST(EndDate AS DATE) >= CAST(GETDATE() AS DATE) AND Status = 'published'")).ToHashSet();
                        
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
                    var activeCampaignBids = (await conn.QueryAsync<int>("SELECT BusinessId FROM Campaigns WHERE CAST(EndDate AS DATE) >= CAST(GETDATE() AS DATE) AND Status = 'published'")).ToHashSet();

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
                            var activeCampaignBids = (await conn.QueryAsync<int>("SELECT BusinessId FROM Campaigns WHERE CAST(EndDate AS DATE) >= CAST(GETDATE() AS DATE) AND Status = 'published'")).ToHashSet();
                            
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
                    var activeCampaignBids = (await conn.QueryAsync<int>("SELECT BusinessId FROM Campaigns WHERE CAST(EndDate AS DATE) >= CAST(GETDATE() AS DATE) AND Status = 'published'")).ToHashSet();
                    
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
        var activeCampaignBids = (await conn.QueryAsync<int>("SELECT BusinessId FROM Campaigns WHERE CAST(EndDate AS DATE) >= CAST(GETDATE() AS DATE) AND Status = 'published'")).ToHashSet();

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
        (OllamaFailure.InvalidResponse, "en") => "Yeri received an invalid response. Please try again.",
        (OllamaFailure.InvalidResponse, "ar") => "تلقى Yeri استجابة غير صالحة. يرجى المحاولة مجددًا.",
        (OllamaFailure.InvalidResponse, _) => "Yeri geçersiz bir yanıt aldı. Lütfen tekrar dene.",
        (_, "en") => "Yeri cannot reach the local Ollama service or it took too long. Please check Ollama and try again.",
        (_, "ar") => "تعذر على Yeri الاتصال بخدمة Ollama المحلية أو استغرقت الاستجابة وقتًا طويلاً. يرجى التحقق منها والمحاولة مجددًا.",
        _ => "Yeri yerel Ollama servisine ulaşamadı veya yanıt çok uzun sürdü. Ollama'yı kontrol edip tekrar dene."
    };

    private static string Stage21Message(string kind, string? language) => (kind, language) switch
    {
        ("search", "en") => "I understand what you're looking for. Verified business search is coming soon.",
        ("search", "ar") => "فهمت ما تبحث عنه. البحث في الأنشطة التجارية الموثقة سيتوفر قريبًا.",
        ("search", _) => "Ne aradığını anladım. Doğrulanmış işletme araması yakında hazır olacak.",
        ("followup", "en") => "Let's search first; I don't have verified earlier results to refine yet.",
        ("followup", "ar") => "لنبدأ بالبحث أولًا؛ لا توجد لدي نتائج سابقة موثقة لتحسينها بعد.",
        ("followup", _) => "Önce bir arama yapalım; henüz düzenleyebileceğim doğrulanmış önceki sonuç yok.",
        ("clarify", "en") => "I didn't quite understand. Could you say that another way?",
        ("clarify", "ar") => "لم أفهم طلبك تمامًا. هل يمكنك صياغته بطريقة أخرى؟",
        _ => "Tam anlayamadım. Başka bir şekilde söyler misin?"
    };
}

public class ChatRequest
{
    public string Message { get; set; } = string.Empty;
    public string? Language { get; set; }
    public List<int>? PreviousResultIds { get; set; }
    public decimal? UserLat { get; set; }
    public decimal? UserLng { get; set; }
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
