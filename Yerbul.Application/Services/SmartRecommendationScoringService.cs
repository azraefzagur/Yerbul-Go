namespace Yerbul.Application.Services;

/// <summary>
/// Organic scoring weights, expressed as whole percentages. Premium status is deliberately absent.
/// </summary>
public sealed record RecommendationWeights(
    int CampaignAdvantage,
    int Distance,
    int UserPreferences,
    int BusinessRating)
{
    public static RecommendationWeights ModelB { get; } = new(40, 25, 20, 15);

    public void Validate()
    {
        if (CampaignAdvantage is < 0 or > 100 || Distance is < 0 or > 100 ||
            UserPreferences is < 0 or > 100 || BusinessRating is < 0 or > 100 ||
            CampaignAdvantage + Distance + UserPreferences + BusinessRating != 100)
        {
            throw new ArgumentException("Recommendation weights must be between 0 and 100 and sum to 100.");
        }
    }
}

/// <summary>
/// Each supplied value is an observed 0-100 subscore. Null means unknown, not zero.
/// YeriRankingService derives these values from verified search data and user history.
/// </summary>
public sealed record RecommendationSubscores(
    decimal? CampaignAdvantage,
    decimal? Distance,
    decimal? UserPreferences,
    decimal? BusinessRating);

public sealed record RecommendationCriterionResult(
    string Criterion,
    int WeightPercent,
    decimal? Subscore,
    decimal? Contribution);

public sealed record RecommendationScoreResult(
    decimal? DefinitiveScore,
    decimal LowerBound,
    decimal UpperBound,
    int CoveragePercent,
    IReadOnlyList<RecommendationCriterionResult> Criteria);

public sealed record ScoredRecommendation(
    int BusinessId,
    decimal? VerifiedStraightLineDistanceKm,
    RecommendationScoreResult Score);

public enum RecommendationSortMode
{
    Balanced,
    ExplicitNearest
}

/// <summary>
/// Pure calculation service. It has no database, AI, account or application-state dependency.
/// </summary>
public sealed class SmartRecommendationScoringService
{
    public RecommendationScoreResult Score(
        RecommendationSubscores subscores,
        RecommendationWeights? weights = null)
    {
        ArgumentNullException.ThrowIfNull(subscores);
        weights ??= RecommendationWeights.ModelB;
        weights.Validate();

        var criteria = new[]
        {
            Calculate("CampaignAdvantage", subscores.CampaignAdvantage, weights.CampaignAdvantage),
            Calculate("Distance", subscores.Distance, weights.Distance),
            Calculate("UserPreferences", subscores.UserPreferences, weights.UserPreferences),
            Calculate("BusinessRating", subscores.BusinessRating, weights.BusinessRating)
        };

        var coverage = criteria.Where(c => c.Subscore.HasValue).Sum(c => c.WeightPercent);
        var lowerBound = criteria.Sum(c => c.Contribution ?? 0m);
        var upperBound = lowerBound + 100m - coverage;

        return new RecommendationScoreResult(
            coverage == 100 ? lowerBound : null,
            lowerBound,
            upperBound,
            coverage,
            criteria);
    }

    /// <summary>
    /// Explicit-nearest requests retain distance-first ordering regardless of score weights.
    /// The caller must calculate and verify straight-line distances from actual coordinates.
    /// </summary>
    public IReadOnlyList<ScoredRecommendation> Rank(
        IEnumerable<ScoredRecommendation> recommendations,
        RecommendationSortMode mode = RecommendationSortMode.Balanced)
    {
        ArgumentNullException.ThrowIfNull(recommendations);
        var candidates = recommendations.ToList();

        if (mode == RecommendationSortMode.ExplicitNearest)
        {
            if (candidates.Any(c => c.VerifiedStraightLineDistanceKm is null or < 0))
            {
                throw new InvalidOperationException(
                    "Explicit-nearest ranking requires a verified distance for every candidate.");
            }

            return candidates
                .OrderBy(c => c.VerifiedStraightLineDistanceKm)
                .ThenByDescending(c => c.Score.DefinitiveScore.HasValue)
                .ThenByDescending(c => c.Score.DefinitiveScore ?? c.Score.LowerBound)
                .ThenBy(c => c.BusinessId)
                .ToList();
        }

        if (mode != RecommendationSortMode.Balanced)
        {
            throw new ArgumentOutOfRangeException(nameof(mode));
        }

        // Incomplete scores follow complete scores; their lower bounds are not presented as final scores.
        return candidates
            .OrderByDescending(c => c.Score.DefinitiveScore.HasValue)
            .ThenByDescending(c => c.Score.DefinitiveScore ?? c.Score.LowerBound)
            .ThenByDescending(c => c.Score.CoveragePercent)
            .ThenBy(c => c.BusinessId)
            .ToList();
    }

    private static RecommendationCriterionResult Calculate(string name, decimal? score, int weight)
    {
        if (score is < 0 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(score), $"{name} subscore must be between 0 and 100.");
        }

        return new RecommendationCriterionResult(
            name,
            weight,
            score,
            score.HasValue ? score.Value * weight / 100m : null);
    }
}
