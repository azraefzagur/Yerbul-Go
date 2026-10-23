using System.Globalization;
using System.Text.Json;
using Yerbul.Domain.Interfaces;
using Yerbul.Infrastructure.Repositories;

namespace Yerbul.Application.Services;

public sealed record YeriRecommendationQuery(
    string? CategoryTerm, string? ProductTerm, bool CampaignOnly,
    decimal? UserLat, decimal? UserLng, decimal? MaxDistanceKm,
    decimal? BudgetAmount, string? BudgetCurrency, bool OpenNow,
    bool NearestFirst, int UserId, bool ExpandNearby = false);

public sealed record YeriRecommendationSearchResult(
    IReadOnlyList<YeriRecommendation> Results, decimal? SearchedRadiusKm,
    bool Expanded, bool UnsupportedBudgetCurrency);

public sealed class YeriRecommendationService
{
    private const int ResultLimit = 8;
    private readonly IYeriRecommendationRepository _repository;
    private readonly IProfileRepository _profiles;
    private readonly IUserBusinessVisitRepository _visits;

    public YeriRecommendationService(IYeriRecommendationRepository repository,
        IProfileRepository profiles, IUserBusinessVisitRepository visits)
    {
        _repository = repository;
        _profiles = profiles;
        _visits = visits;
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

        var zone = CampaignTimeZone();
        var localNow = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zone);
        var eligible = candidates.Where(candidate =>
            (!query.BudgetAmount.HasValue || VerifiedPrice(candidate, query.ProductTerm) is { } price &&
                price <= query.BudgetAmount.Value) &&
            (!query.OpenNow || IsOpenNow(candidate, localNow))).ToList();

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
        var visitedBusinesses = new HashSet<int>();
        if (query.UserId > 0)
        {
            var profile = await _profiles.GetByUserIdAsync(query.UserId);
            preferredCategories = PreferredCategoryIds(profile?.Preferences);
            var visits = await _visits.GetFrequentVisitsAsync(query.UserId, 50);
            foreach (var visit in visits)
                visitedBusinesses.Add(Convert.ToInt32(visit.BusinessId, CultureInfo.InvariantCulture));
        }
        var visitedCategories = candidates.Where(candidate => visitedBusinesses.Contains(candidate.Id) &&
            candidate.CategoryId.HasValue).Select(candidate => candidate.CategoryId!.Value).ToHashSet();
        var distanceScaleKm = (double)(searchedRadius ?? 25m);
        foreach (var candidate in nearby)
            candidate.ScoreBreakdown = Score(candidate, preferredCategories, visitedBusinesses,
                visitedCategories, distanceScaleKm);

        var ranked = query.NearestFirst && query.UserLat.HasValue && query.UserLng.HasValue
            ? nearby.OrderBy(candidate => candidate.DistanceKm ?? double.MaxValue)
                .ThenByDescending(candidate => candidate.ScoreBreakdown!.Total)
                .ThenBy(candidate => candidate.Id)
            : nearby.OrderByDescending(candidate => candidate.ScoreBreakdown!.Total)
                .ThenBy(candidate => candidate.DistanceKm ?? double.MaxValue)
                .ThenBy(candidate => candidate.Id);

        return new(ranked.Take(ResultLimit).ToList(), searchedRadius,
            searchedRadius > query.MaxDistanceKm, false);
    }

    private static decimal? VerifiedPrice(YeriRecommendation candidate, string? productTerm)
    {
        if (!string.IsNullOrWhiteSpace(productTerm)) return candidate.MatchedProductPrice;
        var prices = new decimal?[] { candidate.LowestMenuPrice, candidate.CampaignFixedPrice };
        return prices.Where(price => price.HasValue).Min();
    }

    private static YeriRecommendationScore Score(YeriRecommendation candidate,
        HashSet<int> preferredCategories, HashSet<int> visitedBusinesses,
        HashSet<int> visitedCategories, double distanceScaleKm)
    {
        var campaign = candidate.HasCampaign ? 100d : 0d;
        var distance = candidate.DistanceKm is { } km ? DistanceScore(km, distanceScaleKm) : (double?)null;
        var preference = PreferenceScore(candidate, preferredCategories, visitedBusinesses, visitedCategories);
        var availableWeight = 0.40d + (distance.HasValue ? 0.30d : 0d) + (preference.HasValue ? 0.30d : 0d);
        var campaignWeight = 0.40d / availableWeight;
        var distanceWeight = distance.HasValue ? 0.30d / availableWeight : 0d;
        var preferenceWeight = preference.HasValue ? 0.30d / availableWeight : 0d;
        var total = campaign * campaignWeight + (distance ?? 0d) * distanceWeight +
            (preference ?? 0d) * preferenceWeight;
        return new(campaign, distance, preference, total,
            campaignWeight, distanceWeight, preferenceWeight);
    }

    private static double? PreferenceScore(YeriRecommendation candidate,
        HashSet<int> preferredCategories, HashSet<int> visitedBusinesses,
        HashSet<int> visitedCategories)
    {
        if (preferredCategories.Count == 0 && visitedBusinesses.Count == 0) return null;
        if (visitedBusinesses.Contains(candidate.Id)) return 100d;
        if (candidate.CategoryId is { } categoryId)
        {
            if (preferredCategories.Contains(categoryId)) return 100d;
            if (visitedCategories.Contains(categoryId)) return 75d;
            if (preferredCategories.Count > 0 || visitedCategories.Count > 0) return 0d;
        }
        // A known business ID can also be compared with a nonempty visit history.
        // No visit match is a measured mismatch, even if its category is unavailable.
        if (visitedBusinesses.Count > 0 && candidate.Id > 0) return 0d;
        return null;
    }

    private static double DistanceScore(double distanceKm, double distanceScaleKm)
    {
        // 0 km => 100; the searched radius (5/10/25 km, or an explicit radius) => 0.
        return 100d * (1d - Math.Clamp(distanceKm / distanceScaleKm, 0d, 1d));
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

    private static TimeZoneInfo CampaignTimeZone()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.FindSystemTimeZoneById("Turkey Standard Time"); }
    }
}
