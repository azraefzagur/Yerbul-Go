using Yerbul.Infrastructure.Data;

namespace Yerbul.Web.Services;

public sealed class PublicCampaignDto
{
    public int Id { get; set; }
    public int BusinessId { get; set; }
    public string? BusinessName { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? Conditions { get; set; }
    public string? BadgeText { get; set; }
    public int? DiscountRate { get; set; }
    public string? Category { get; set; }
    public string? Address { get; set; }
    public string? ImageUrl { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string? Status { get; set; }
    public double? DistanceKm { get; set; }
    public string? Distance => DistanceKm.HasValue ? $"{DistanceKm.Value:0.#} km (kuş uçuşu)" : null;
    public string? DiscountLabel => !string.IsNullOrWhiteSpace(BadgeText)
        ? BadgeText : DiscountRate is > 0 ? $"%{DiscountRate} indirim" : null;
}

public static class PublicCampaignData
{
    public const string Select = @"
        SELECT c.Id, b.Id AS BusinessId, b.Name AS BusinessName,
               c.Title, c.Description, c.Conditions, c.BadgeText, c.DiscountRate,
               cat.Name AS Category, b.Address, b.Latitude, b.Longitude,
               c.ImageUrl, c.StartDate, c.EndDate, c.Status
        FROM Campaigns c
        JOIN Businesses b ON b.Id = c.BusinessId
        LEFT JOIN Categories cat ON cat.Id = b.CategoryId
        WHERE " + CampaignVisibilitySql.Predicate;

    public static bool ValidCoordinates(double? latitude, double? longitude) =>
        latitude is >= -90 and <= 90 && longitude is >= -180 and <= 180;

    public static void SetDistances(IEnumerable<PublicCampaignDto> campaigns, double? latitude, double? longitude)
    {
        if (!ValidCoordinates(latitude, longitude)) return;
        const double earthRadiusKm = 6371.0088;
        foreach (var campaign in campaigns)
        {
            if (!campaign.Latitude.HasValue || !campaign.Longitude.HasValue) continue;
            var lat1 = latitude!.Value * Math.PI / 180;
            var lat2 = (double)campaign.Latitude.Value * Math.PI / 180;
            var deltaLat = lat2 - lat1;
            var deltaLon = ((double)campaign.Longitude.Value - longitude!.Value) * Math.PI / 180;
            var a = Math.Pow(Math.Sin(deltaLat / 2), 2) +
                    Math.Cos(lat1) * Math.Cos(lat2) * Math.Pow(Math.Sin(deltaLon / 2), 2);
            campaign.DistanceKm = Math.Round(2 * earthRadiusKm * Math.Asin(Math.Min(1, Math.Sqrt(a))), 1);
        }
    }
}
