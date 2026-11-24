using Yerbul.Infrastructure.Repositories;

namespace Yerbul.Application.Services;

public sealed record YeriPreferenceHistory(
    IReadOnlySet<int> PreferredCategories,
    IReadOnlyDictionary<int, int> BusinessVisits,
    IReadOnlyDictionary<int, int> CategoryVisits);

/// <summary>Maps verified application data to Model B. No LLM-generated score enters ranking.</summary>
public sealed class YeriRankingService(SmartRecommendationScoringService scoring)
{
    public IReadOnlyList<YeriRecommendation> Rank(IReadOnlyList<YeriRecommendation> candidates,
        YeriPreferenceHistory history, decimal distanceScaleKm, bool nearestFirst)
    {
        if (distanceScaleKm <= 0) throw new ArgumentOutOfRangeException(nameof(distanceScaleKm));
        var scores = candidates.Select(candidate =>
        {
            decimal? distance = candidate.DistanceKm is { } km && double.IsFinite(km) && km >= 0
                ? (decimal)km : null;
            var subscores = new RecommendationSubscores(
                candidate.HasCampaign ? 100m : 0m,
                distance.HasValue ? 100m * (1m - Math.Clamp(distance.Value / distanceScaleKm, 0m, 1m)) : null,
                PreferenceScore(candidate, history),
                candidate.VerifiedReviewCount >= 3 && candidate.VerifiedReviewRating is >= 0 and <= 10
                    ? candidate.VerifiedReviewRating * 10m : null);
            var score = scoring.Score(subscores);
            candidate.ScoreBreakdown = new YeriRecommendationScore(score.DefinitiveScore,
                score.LowerBound, score.UpperBound, score.CoveragePercent,
                score.Criteria.Select(c => new YeriRecommendationCriterion(
                    c.Criterion, c.WeightPercent, c.Subscore, c.Contribution)).ToArray());
            return new ScoredRecommendation(candidate.Id, distance, score);
        }).ToArray();

        // Unknown coordinates cannot compete in an explicitly nearest list.
        var ordered = scoring.Rank(nearestFirst ? scores.Where(s => s.VerifiedStraightLineDistanceKm.HasValue) : scores,
            nearestFirst ? RecommendationSortMode.ExplicitNearest : RecommendationSortMode.Balanced);
        var byId = candidates.ToDictionary(c => c.Id);
        return ordered.Select(s => byId[s.BusinessId]).ToArray();
    }

    private static decimal? PreferenceScore(YeriRecommendation candidate, YeriPreferenceHistory history)
    {
        if (history.PreferredCategories.Count == 0 && history.BusinessVisits.Count == 0) return null;
        if (candidate.CategoryId is { } preferred && history.PreferredCategories.Contains(preferred)) return 100m;
        history.BusinessVisits.TryGetValue(candidate.Id, out var visits);
        var direct = Math.Clamp(visits, 0, 10) * 10m;
        var category = candidate.CategoryId is { } id && history.CategoryVisits.TryGetValue(id, out var count)
            ? Math.Clamp(count, 0, 10) * 7.5m : 0m;
        return Math.Max(direct, category);
    }
}
