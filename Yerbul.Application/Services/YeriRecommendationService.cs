using System.Globalization;
using System.Text.Json;
using Yerbul.Domain;
using Yerbul.Domain.Interfaces;
using Yerbul.Infrastructure.Repositories;

namespace Yerbul.Application.Services;

public sealed record YeriRecommendationQuery(
    string? CategoryTerm, string? ProductTerm, bool CampaignOnly,
    decimal? UserLat, decimal? UserLng, decimal? MaxDistanceKm,
    decimal? BudgetAmount, string? BudgetCurrency, bool OpenNow,
    bool NearestFirst, int UserId, bool ExpandNearby = false,
    IReadOnlyList<int>? ExcludedIds = null, bool UnverifiedCriteria = false,
    IReadOnlyList<string>? RequiredFeatures = null);

public sealed record YeriRecommendationSearchResult(
    IReadOnlyList<YeriRecommendation> Results, decimal? SearchedRadiusKm,
    bool Expanded, bool UnsupportedBudgetCurrency);

public sealed class YeriRecommendationService
{
    private const int ResultLimit = 8;
    private readonly IYeriRecommendationRepository _repository;
    private readonly IProfileRepository _profiles;
    private readonly IUserBusinessVisitRepository _visits;
    private readonly YeriRankingService _ranking;

    public YeriRecommendationService(IYeriRecommendationRepository repository,
        IProfileRepository profiles, IUserBusinessVisitRepository visits, YeriRankingService ranking)
    {
        _repository = repository;
        _profiles = profiles;
        _visits = visits;
        _ranking = ranking;
    }

    public async Task<YeriRecommendationSearchResult> SearchAsync(
        YeriRecommendationQuery query, CancellationToken cancellationToken)
    {
        if (query.BudgetAmount.HasValue && query.BudgetCurrency is not (null or "TRY"))
            return new(Array.Empty<YeriRecommendation>(), query.MaxDistanceKm, false, true);

        decimal?[] radii = query.ExpandNearby && query.MaxDistanceKm == 5m &&
                    query.UserLat.HasValue && query.UserLng.HasValue
            ? new decimal?[] { 5m, 10m, 25m }
            : new decimal?[] { query.MaxDistanceKm };
        var candidateRadius = radii[^1];
        var candidates = await _repository.SearchAsync(query.CategoryTerm, query.ProductTerm,
            query.CampaignOnly, query.UserLat, query.UserLng, candidateRadius, cancellationToken);

        var zone = TurkeyClock.TimeZone;
        var localNow = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zone);
        var eligible = candidates.Where(candidate =>
            HasRequiredFeatures(candidate.Amenities, query.RequiredFeatures) &&
            (query.ExcludedIds is null || !query.ExcludedIds.Contains(candidate.Id)) &&
            (!query.BudgetAmount.HasValue || VerifiedPrice(candidate, query.ProductTerm) is { } price &&
                price <= query.BudgetAmount.Value) &&
            (!query.OpenNow || IsOpenNow(candidate, localNow))).ToList();
        if (query.RequiredFeatures is { Count: > 0 })
            foreach (var candidate in eligible) candidate.MatchedFeatures = query.RequiredFeatures.ToArray();

        decimal? searchedRadius = query.MaxDistanceKm;
        List<YeriRecommendation> nearby = eligible;
        if (candidateRadius.HasValue)
        {
            foreach (var radius in radii)
            {
                if (!radius.HasValue) continue;
                searchedRadius = radius;
                nearby = eligible.Where(candidate => candidate.DistanceKm.HasValue &&
                    candidate.DistanceKm.Value <= (double)radius.Value).ToList();
                if (nearby.Count > 0) break;
            }
        }

        var preferredCategories = new HashSet<int>();
        var businessVisits = new Dictionary<int, int>();
        var categoryVisits = new Dictionary<int, int>();
        if (query.UserId > 0)
        {
            var profile = await _profiles.GetByUserIdAsync(query.UserId);
            preferredCategories = PreferredCategoryIds(profile?.Preferences);
            var visits = await _visits.GetFrequentVisitsAsync(query.UserId, 50);
            foreach (var visit in visits)
            {
                int businessId = Convert.ToInt32(visit.BusinessId, CultureInfo.InvariantCulture);
                int count = Math.Max(0, Convert.ToInt32(visit.VisitCount, CultureInfo.InvariantCulture));
                businessVisits[businessId] = count;
                if (visit.CategoryId is not null)
                {
                    int categoryId = Convert.ToInt32(visit.CategoryId, CultureInfo.InvariantCulture);
                    categoryVisits[categoryId] = categoryVisits.GetValueOrDefault(categoryId) + count;
                }
            }
        }
        var ranked = _ranking.Rank(nearby,
            new YeriPreferenceHistory(preferredCategories, businessVisits, categoryVisits),
            searchedRadius ?? 25m, query.NearestFirst && query.UserLat.HasValue && query.UserLng.HasValue);

        return new(ranked.Take(ResultLimit).ToList(), searchedRadius,
            searchedRadius > query.MaxDistanceKm, false);
    }

    private static bool HasRequiredFeatures(string? amenities, IReadOnlyList<string>? required)
    {
        if (required is null || required.Count == 0) return true;
        if (string.IsNullOrWhiteSpace(amenities)) return false;
        try
        {
            using var document = JsonDocument.Parse(amenities);
            return document.RootElement.ValueKind == JsonValueKind.Object && required.All(key =>
                document.RootElement.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.True);
        }
        catch (JsonException) { return false; }
    }

    private static decimal? VerifiedPrice(YeriRecommendation candidate, string? productTerm)
    {
        if (!string.IsNullOrWhiteSpace(productTerm)) return candidate.MatchedProductPrice;
        var prices = new decimal?[] { candidate.LowestMenuPrice, candidate.CampaignFixedPrice };
        return prices.Where(price => price.HasValue).Min();
    }

    private static HashSet<int> PreferredCategoryIds(string? json)
    {
        var ids = new HashSet<int>();
        if (string.IsNullOrWhiteSpace(json)) return ids;
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object ||
                !document.RootElement.TryGetProperty("preferredCategories", out var categories) ||
                categories.ValueKind != JsonValueKind.Array) return ids;
            foreach (var category in categories.EnumerateArray())
                if (category.ValueKind == JsonValueKind.Object &&
                    category.TryGetProperty("id", out var id) &&
                    id.ValueKind == JsonValueKind.Number && id.TryGetInt32(out var value)) ids.Add(value);
        }
        catch (JsonException) { /* Missing preference history must not block a search. */ }
        return ids;
    }

    private static bool IsOpenNow(YeriRecommendation candidate, DateTimeOffset now)
    {
        if (!candidate.OpenTime.HasValue || !candidate.CloseTime.HasValue ||
            string.IsNullOrWhiteSpace(candidate.WorkingDays)) return false;
        var days = candidate.WorkingDays.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var labels = new[] { "Paz", "Pzt", "Sal", "Çar", "Per", "Cum", "Cmt" };
        bool worksOn(DayOfWeek day) => days.Contains(labels[(int)day], StringComparer.Create(new CultureInfo("tr-TR"), true));
        var time = now.TimeOfDay;
        var open = candidate.OpenTime.Value;
        var close = candidate.CloseTime.Value;
        if (open <= close) return worksOn(now.DayOfWeek) && time >= open && time <= close;
        return worksOn(now.DayOfWeek) && time >= open ||
               worksOn(now.AddDays(-1).DayOfWeek) && time <= close;
    }

}
