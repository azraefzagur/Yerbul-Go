using System.Dynamic;
using Yerbul.Application.Services;
using Yerbul.Domain.Entities;
using Yerbul.Domain.Interfaces;
using Yerbul.Infrastructure.Repositories;

public static class RankingChecks
{
    public static async Task Run()
    {
        static void Check(bool valid, string name) {
            if (!valid) throw new Exception(name);
            Console.WriteLine("PASS " + name);
        }
        var ranking = new YeriRankingService(new SmartRecommendationScoringService());
        var empty = new YeriPreferenceHistory(new HashSet<int>(), new Dictionary<int, int>(), new Dictionary<int, int>());
        var preferred = empty with { PreferredCategories = new HashSet<int> { 2 } };
        var full = new YeriRecommendation { Id = 1, CategoryId = 2, CampaignId = 1,
            DistanceKm = 1, VerifiedReviewRating = 8, VerifiedReviewCount = 3 };
        ranking.Rank(new[] { full }, preferred, 5, false);
        Check(full.ScoreBreakdown!.Total == 92m, "Model B integration: 40 campaign + 20 distance + 20 preference + 12 reviews = 92");
        Check(full.ScoreBreakdown.Criteria.Select(c => c.WeightPercent).SequenceEqual(new[] { 40, 25, 20, 15 }),
            "Live scoring uses the Model B weights");
        var unknown = new YeriRecommendation { Id = 2, CampaignId = 1 };
        ranking.Rank(new[] { unknown }, empty, 5, false);
        Check(unknown.ScoreBreakdown is { Total: null, LowerBound: 40, UpperBound: 100, CoveragePercent: 40 },
            "Missing data retains fixed weights and is not promoted to 100 points");
        full.VerifiedReviewCount = 2;
        ranking.Rank(new[] { full }, preferred, 5, false);
        Check(full.ScoreBreakdown!.Total is null && full.ScoreBreakdown.CoveragePercent == 85,
            "Fewer than three analyzed reviews cannot provide a rating contribution");

        var close = new YeriRecommendation { Id = 3, CategoryId = 3, DistanceKm = 0.1 };
        var campaign = new YeriRecommendation { Id = 4, CategoryId = 3, DistanceKm = 4, CampaignId = 1 };
        Check(ranking.Rank(new[] { close, campaign }, empty, 5, false)[0].Id == 4,
            "Balanced search gives campaign its configured influence");
        Check(ranking.Rank(new[] { close, campaign, unknown }, empty, 5, true).Select(r => r.Id)
            .SequenceEqual(new[] { 3, 4 }), "Explicit nearest beats campaign and omits unknown distances");

        var visits = empty with { BusinessVisits = new Dictionary<int, int> { [4] = 1 } };
        ranking.Rank(new[] { campaign }, visits, 5, false);
        var once = campaign.ScoreBreakdown!.Criteria.Single(c => c.Criterion == "UserPreferences").Subscore;
        visits = visits with { BusinessVisits = new Dictionary<int, int> { [4] = 10 } };
        ranking.Rank(new[] { campaign }, visits, 5, false);
        Check(once == 10 && campaign.ScoreBreakdown!.Criteria.Single(c => c.Criterion == "UserPreferences").Subscore == 100,
            "Repeated visits have more influence than one visit");

        var candidates = new List<YeriRecommendation> {
            new() { Id = 100, CategoryId = 2 },
            new() { Id = 101, CategoryId = 3 }
        };
        dynamic visit = new ExpandoObject();
        visit.BusinessId = 999; // Not part of this search's candidates.
        visit.CategoryId = 3;
        visit.VisitCount = 10;
        var repo = Stub<IYeriRecommendationRepository>.Make((_, _) => Task.FromResult<IReadOnlyList<YeriRecommendation>>(candidates));
        var profiles = Stub<IProfileRepository>.Make((_, _) => Task.FromResult<Profile?>(new Profile()));
        var historyRepo = Stub<IUserBusinessVisitRepository>.Make((_, _) =>
            Task.FromResult<IEnumerable<dynamic>>(new dynamic[] { visit }));
        var service = new YeriRecommendationService(repo, profiles, historyRepo, ranking);
        var result = await service.SearchAsync(new YeriRecommendationQuery(null, null, false,
            null, null, null, null, null, false, false, 42), default);
        Check(result.Results[0].Id == 101, "History outside the candidate list still personalizes category ranking");
        profiles = Stub<IProfileRepository>.Make((_, _) => Task.FromResult<Profile?>(new Profile {
            Preferences = """{"preferredCategories":[{"id":2}]}"""
        }));
        service = new YeriRecommendationService(repo, profiles, historyRepo, ranking);
        result = await service.SearchAsync(new YeriRecommendationQuery(null, null, false,
            null, null, null, null, null, false, false, 42), default);
        Check(result.Results[0].Id == 100, "Persisted explicit preferences outrank inferred category history");
        result = await service.SearchAsync(new YeriRecommendationQuery(null, null, false,
            null, null, null, null, null, false, false, 0), default);
        Check(result.Results.All(r => r.ScoreBreakdown!.Criteria.Single(c => c.Criterion == "UserPreferences").Subscore is null),
            "Anonymous search does not inherit another user's preference scores");
    }
}
