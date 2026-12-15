using Dapper;
using System.Text.Json.Serialization;
using Yerbul.Domain;
using Yerbul.Infrastructure.Data;

namespace Yerbul.Infrastructure.Repositories;

public interface IYeriRecommendationRepository
{
    Task<IReadOnlyList<YeriRecommendation>> SearchAsync(
        string? categoryTerm, string? productTerm, bool campaignOnly,
        decimal? userLat, decimal? userLng, decimal? maxDistanceKm,
        CancellationToken cancellationToken);
}

// Public explanation of the server calculation. An incomplete total is never a definitive score.
public sealed record YeriRecommendationCriterion(string Criterion, int WeightPercent,
    decimal? Subscore, decimal? Contribution);
public sealed record YeriRecommendationScore(
    decimal? Total, decimal LowerBound, decimal UpperBound, int CoveragePercent,
    IReadOnlyList<YeriRecommendationCriterion> Criteria);

public sealed class YeriRecommendation
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int? CategoryId { get; set; }
    public string? Category { get; set; }
    public string? CoverImagePath { get; set; }
    [JsonIgnore]
    public string? Amenities { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public string? MatchedProductName { get; set; }
    public decimal? MatchedProductPrice { get; set; }
    [JsonIgnore]
    public decimal? LowestMenuPrice { get; set; }
    [JsonIgnore]
    public TimeSpan? OpenTime { get; set; }
    [JsonIgnore]
    public TimeSpan? CloseTime { get; set; }
    [JsonIgnore]
    public string? WorkingDays { get; set; }
    public int? CampaignId { get; set; }
    public string? CampaignTitle { get; set; }
    public int? CampaignFixedPrice { get; set; }
    public bool HasCampaign => CampaignId.HasValue;
    public YeriRecommendationScore? ScoreBreakdown { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? MatchedFeatures { get; set; }
    [JsonIgnore]
    public decimal? VerifiedReviewRating { get; set; }
    [JsonIgnore]
    public int VerifiedReviewCount { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? DistanceKm { get; set; }
}

public sealed class YeriRecommendationRepository : IYeriRecommendationRepository
{
    private readonly IDbConnectionFactory _factory;

    public YeriRecommendationRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task<IReadOnlyList<YeriRecommendation>> SearchAsync(
        string? categoryTerm, string? productTerm, bool campaignOnly,
        decimal? userLat, decimal? userLng, decimal? maxDistanceKm,
        CancellationToken cancellationToken)
    {
        categoryTerm = categoryTerm?.Trim();
        productTerm = productTerm?.Trim();
        if (string.IsNullOrEmpty(categoryTerm)) categoryTerm = null;
        if (string.IsNullOrEmpty(productTerm)) productTerm = null;
        if (!ValidCoordinates(userLat, userLng))
        {
            userLat = null;
            userLng = null;
            if (maxDistanceKm.HasValue) return Array.Empty<YeriRecommendation>();
        }
        if (maxDistanceKm is <= 0 or > 100) return Array.Empty<YeriRecommendation>();

        // Campaign dates and HH:mm windows represent local business time in this Turkey-focused app.
        var zone = TurkeyClock.TimeZone;
        var localNow = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zone);
        var today = localNow.Date;
        var clock = new TimeSpan(localNow.Hour, localNow.Minute, 0);

        const string sql = @"
SELECT
    b.Id, b.Name, b.CategoryId, cat.Name AS Category,
    b.CoverImagePath, b.Amenities, b.Latitude, b.Longitude, b.OpenTime, b.CloseTime, b.WorkingDays,
    item.Name AS MatchedProductName, item.Price AS MatchedProductPrice,
    lowest.Price AS LowestMenuPrice,
    campaign.Id AS CampaignId, campaign.Title AS CampaignTitle,
    campaign.FixedPrice AS CampaignFixedPrice,
    CASE WHEN reviews.ReviewCount >= 3 THEN reviews.Rating END AS VerifiedReviewRating,
    COALESCE(reviews.ReviewCount, 0) AS VerifiedReviewCount
FROM Businesses b
LEFT JOIN Categories cat ON cat.Id = b.CategoryId AND cat.IsActive = 1
OUTER APPLY (
    SELECT COUNT(*) AS ReviewCount, AVG(perReview.Score) AS Rating
    FROM Reviews r
    CROSS APPLY (
        SELECT TOP (1) a.ServiceScore, a.CleanlinessScore, a.PriceScore, a.AmbianceScore, a.FoodScore
        FROM ReviewSentimentAnalysis a
        WHERE a.ReviewId = r.Id AND NULLIF(LTRIM(RTRIM(a.RawAIResponse)), '') IS NOT NULL
        ORDER BY a.AnalyzedAt DESC, a.Id DESC
    ) analysis
    CROSS APPLY (
        SELECT AVG(value.Score) AS Score
        FROM (VALUES (analysis.ServiceScore), (analysis.CleanlinessScore),
            (analysis.PriceScore), (analysis.AmbianceScore), (analysis.FoodScore)) value(Score)
        WHERE value.Score BETWEEN 0 AND 10
    ) perReview
    WHERE r.BusinessId = b.Id AND r.IsApproved = 1 AND perReview.Score IS NOT NULL
) reviews
OUTER APPLY (
    SELECT TOP (1) mi.Name, mi.Price
    FROM MenuItems mi
    INNER JOIN MenuCategories mc ON mc.Id = mi.CategoryId AND mc.BusinessId = b.Id AND mc.IsActive = 1
    WHERE @ProductTerm IS NOT NULL AND mi.BusinessId = b.Id AND mi.IsActive = 1
      AND CHARINDEX(@ProductTerm COLLATE Turkish_100_CI_AI, mi.Name COLLATE Turkish_100_CI_AI) > 0
    ORDER BY mi.Name, mi.Id
) item
OUTER APPLY (
    SELECT MIN(mi.Price) AS Price
    FROM MenuItems mi
    INNER JOIN MenuCategories mc ON mc.Id = mi.CategoryId AND mc.BusinessId = b.Id AND mc.IsActive = 1
    WHERE mi.BusinessId = b.Id AND mi.IsActive = 1
) lowest
OUTER APPLY (
    SELECT TOP (1) c.Id, c.Title, c.FixedPrice
    FROM Campaigns c
    WHERE c.BusinessId = b.Id AND c.Status = N'published' AND c.IsActive = 1
      AND c.StartDate <= @Today AND c.EndDate >= @Today AND c.StartDate <= c.EndDate
      AND (c.StartTime IS NULL OR
           (DATALENGTH(c.StartTime) = 10 AND c.StartTime COLLATE Latin1_General_BIN2 LIKE N'[0-2][0-9]:[0-5][0-9]'
            AND TRY_CONVERT(time(0), c.StartTime) IS NOT NULL))
      AND (c.EndTime IS NULL OR
           (DATALENGTH(c.EndTime) = 10 AND c.EndTime COLLATE Latin1_General_BIN2 LIKE N'[0-2][0-9]:[0-5][0-9]'
            AND TRY_CONVERT(time(0), c.EndTime) IS NOT NULL))
      AND COALESCE(TRY_CONVERT(time(0), c.StartTime), CONVERT(time(0), '00:00'))
          <= COALESCE(TRY_CONVERT(time(0), c.EndTime), CONVERT(time(0), '23:59'))
      AND @Clock >= COALESCE(TRY_CONVERT(time(0), c.StartTime), CONVERT(time(0), '00:00'))
      AND @Clock <= COALESCE(TRY_CONVERT(time(0), c.EndTime), CONVERT(time(0), '23:59'))
    ORDER BY c.EndDate, c.Id
) campaign
OUTER APPLY (
    SELECT POWER(SIN((CONVERT(float, b.Latitude) - @UserLat) * PI() / 360.0), 2) +
           COS(@UserLat * PI() / 180.0) * COS(CONVERT(float, b.Latitude) * PI() / 180.0) *
           POWER(SIN((CONVERT(float, b.Longitude) - @UserLng) * PI() / 360.0), 2) AS HaversineA
    WHERE @UserLat IS NOT NULL AND @UserLng IS NOT NULL
      AND b.Latitude BETWEEN -90 AND 90 AND b.Longitude BETWEEN -180 AND 180
) position
WHERE b.IsActive = 1 AND b.IsApproved = 1
  AND (@CategoryTerm IS NULL OR
       (@CategoryAlias IS NOT NULL AND
        CHARINDEX(@CategoryAlias COLLATE Turkish_100_CI_AI, cat.Name COLLATE Turkish_100_CI_AI) > 0) OR
       (@CategoryAlias IS NULL AND
        (CHARINDEX(@CategoryTerm COLLATE Turkish_100_CI_AI, b.Name COLLATE Turkish_100_CI_AI) > 0 OR
         CHARINDEX(@CategoryTerm COLLATE Turkish_100_CI_AI, cat.Name COLLATE Turkish_100_CI_AI) > 0)))
  AND (@ProductTerm IS NULL OR item.Name IS NOT NULL)
  AND (@CampaignOnly = 0 OR campaign.Id IS NOT NULL)
ORDER BY
    CASE WHEN @UserLat IS NOT NULL THEN COALESCE(position.HaversineA, 2.0) END,
    CASE WHEN @CategoryTerm IS NOT NULL AND
              CHARINDEX(@CategoryTerm COLLATE Turkish_100_CI_AI, b.Name COLLATE Turkish_100_CI_AI) > 0 THEN 0 ELSE 1 END,
    b.Name, b.Id;";

        using var connection = _factory.CreateConnection();
        var rows = await connection.QueryAsync<YeriRecommendation>(new CommandDefinition(sql,
            new
            {
                CategoryTerm = categoryTerm,
                CategoryAlias = CategoryAlias(categoryTerm),
                ProductTerm = productTerm,
                CampaignOnly = campaignOnly,
                UserLat = userLat,
                UserLng = userLng,
                Today = today,
                Clock = clock
            }, cancellationToken: cancellationToken));
        var candidates = rows.ToList();
        foreach (var candidate in candidates)
            candidate.DistanceKm = HaversineKm(userLat, userLng, candidate.Latitude, candidate.Longitude);

        if (maxDistanceKm.HasValue)
            candidates = candidates.Where(candidate => candidate.DistanceKm.HasValue &&
                candidate.DistanceKm.Value <= (double)maxDistanceKm.Value).ToList();

        // The SQL candidate order uses the monotonic Haversine term, so the nearest
        // businesses cannot be dropped by the bounded candidate query.
        if (userLat.HasValue)
            candidates = candidates.OrderBy(candidate => candidate.DistanceKm ?? double.MaxValue)
                .ThenBy(candidate => candidate.Id).ToList();
        return candidates;
    }

    private static double? HaversineKm(decimal? lat1, decimal? lng1, decimal? lat2, decimal? lng2)
    {
        if (!ValidCoordinates(lat1, lng1) || !ValidCoordinates(lat2, lng2)) return null;
        const double radiusKm = 6371.0088;
        var latitudeDelta = (double)(lat2!.Value - lat1!.Value) * Math.PI / 180;
        var longitudeDelta = (double)(lng2!.Value - lng1!.Value) * Math.PI / 180;
        var a = Math.Pow(Math.Sin(latitudeDelta / 2), 2) +
                Math.Cos((double)lat1.Value * Math.PI / 180) *
                Math.Cos((double)lat2.Value * Math.PI / 180) *
                Math.Pow(Math.Sin(longitudeDelta / 2), 2);
        return radiusKm * 2 * Math.Asin(Math.Sqrt(Math.Clamp(a, 0, 1)));
    }

    private static bool ValidCoordinates(decimal? lat, decimal? lng) =>
        lat is >= -90 and <= 90 && lng is >= -180 and <= 180;

    private static string? CategoryAlias(string? term) => term?.ToLowerInvariant() switch
    {
        "kafe" => "kafe",
        "market" => "market",
        "eczane" or "eczaneler" or "eczaneleri" or "pharmacy" or "pharmacies" => "eczane",
        "restoran" => "restoran",
        "kafeler" or "kafeleri" => "kafe",
        "marketler" or "marketleri" => "market",
        "restoranlar" or "restoranları" => "restoran",
        "cafe" or "café" or "cafes" or "coffee shop" or "coffee shops" or "مقهى" or "مقاهي" => "kafe",
        "restaurant" or "restaurants" or "مطعم" or "مطاعم" => "restoran",
        "grocery" or "grocery store" or "supermarket" or "سوبرماركت" or "بقالة" or "متجر" => "market",
        _ => null
    };

}
