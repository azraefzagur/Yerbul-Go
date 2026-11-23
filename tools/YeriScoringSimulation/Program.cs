using System.Text;
using Yerbul.Application.Services;

Console.OutputEncoding = Encoding.UTF8;

var scoring = new SmartRecommendationScoringService();
var businesses = new[]
{
    new FictionalBusiness(1, "Bereket Kafe", false, 4m, new(90m, 60m, 80m, 70m)),
    new FictionalBusiness(2, "Meydan Bistro", true, 3m, new(65m, 70m, 75m, 80m)),
    new FictionalBusiness(3, "Köşe Market", false, 1m, new(30m, 90m, 70m, 65m)),
    new FictionalBusiness(4, "Ufuk Restoran", false, 8m, new(45m, 20m, 60m, 95m)),
    new FictionalBusiness(5, "Parıltı Kafe", true, 2m, new(20m, 80m, 50m, 60m))
};

var modelB = RecommendationWeights.ModelB;
var distanceHeavy = new RecommendationWeights(20, 60, 10, 10);

PrintRanking("Model B: kampanya 40 / mesafe 25 / tercih 20 / puan 15", modelB);
PrintRanking("Karşılaştırma: kampanya 20 / mesafe 60 / tercih 10 / puan 10", distanceHeavy);

Console.WriteLine();
Console.WriteLine("Açık 'en yakın' isteği: " + string.Join(" > ",
    scoring.Rank(
        businesses.Select(b => new ScoredRecommendation(b.Id, b.DistanceKm, scoring.Score(b.Subscores))),
        RecommendationSortMode.ExplicitNearest)
    .Select(r => businesses.Single(b => b.Id == r.BusinessId).Name)));

var incomplete = scoring.Score(new RecommendationSubscores(null, 80m, 50m, null));
Console.WriteLine();
Console.WriteLine($"Eksik veri örneği: kapsam %{incomplete.CoveragePercent}, " +
    $"alt sınır {incomplete.LowerBound:0.##}, üst sınır {incomplete.UpperBound:0.##}, " +
    $"kesin puan {(incomplete.DefinitiveScore.HasValue ? incomplete.DefinitiveScore.Value.ToString("0.##") : "bilinmiyor")}");

var withoutPlus = businesses.Select(b => b with { IsPlus = false }).ToArray();
var withPlus = businesses.Select(b => b with { IsPlus = true }).ToArray();
var withoutPlusScores = withoutPlus.Select(b => scoring.Score(b.Subscores).DefinitiveScore).ToArray();
var withPlusScores = withPlus.Select(b => scoring.Score(b.Subscores).DefinitiveScore).ToArray();
Console.WriteLine("Plus kapalı/açık organik skorlar: " +
    (withoutPlusScores.SequenceEqual(withPlusScores) ? "aynı" : "FARKLI"));

void PrintRanking(string title, RecommendationWeights weights)
{
    Console.WriteLine();
    Console.WriteLine(title);
    Console.WriteLine("Sıra | Hayali işletme     | Plus | Kampanya | Mesafe | Tercih | Puan  | Toplam");

    var ordered = scoring.Rank(businesses.Select(b =>
        new ScoredRecommendation(b.Id, b.DistanceKm, scoring.Score(b.Subscores, weights))));

    for (var index = 0; index < ordered.Count; index++)
    {
        var row = ordered[index];
        var business = businesses.Single(b => b.Id == row.BusinessId);
        var parts = row.Score.Criteria;
        Console.WriteLine(
            $"{index + 1,4} | {business.Name,-18} | {(business.IsPlus ? "Evet" : "Hayır"),-5} | " +
            $"{parts[0].Contribution,8:0.##} | {parts[1].Contribution,6:0.##} | " +
            $"{parts[2].Contribution,6:0.##} | {parts[3].Contribution,5:0.##} | " +
            $"{row.Score.DefinitiveScore,6:0.##}");
    }
}

internal sealed record FictionalBusiness(
    int Id,
    string Name,
    bool IsPlus,
    decimal DistanceKm,
    RecommendationSubscores Subscores);
