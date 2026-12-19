using Yerbul.Domain.Entities;

namespace Yerbul.Web.Models;

/// <summary>
/// Business shape returned by anonymous endpoints (/api/businesses and
/// /api/businesses/{id}). Property names match <see cref="Business"/> so the
/// JSON the frontend reads is unchanged, minus internal fields: owner id,
/// rejection reason, legacy subscription columns, featured flags, original
/// language and timestamps. Owners read their full record from /api/businesses/me.
/// </summary>
public sealed class PublicBusinessDto {
    public int Id { get; init; }
    public int? CategoryId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string? Phone { get; init; }
    public string? Address { get; init; }
    public int? CityId { get; init; }
    public int? DistrictId { get; init; }
    public int? NeighborhoodId { get; init; }
    public TimeSpan? OpenTime { get; init; }
    public TimeSpan? CloseTime { get; init; }
    public string WorkingDays { get; init; } = string.Empty;
    public string? Website { get; init; }
    public string? Instagram { get; init; }
    public string? Facebook { get; init; }
    public string? Twitter { get; init; }
    public string? VideoUrl { get; init; }
    public string? Services { get; init; }
    public string? Amenities { get; init; }
    public string? PriceRange { get; init; }
    public string? LogoPath { get; init; }
    public string? CoverImagePath { get; init; }
    public decimal? Latitude { get; init; }
    public decimal? Longitude { get; init; }
    public decimal? Rating { get; init; }
    public bool IsPlus { get; init; }

    // Public endpoints only ever return active, approved businesses, so these
    // are always true. Kept because saved-routes.js filters on them.
    public bool IsActive { get; init; }
    public bool IsApproved { get; init; }

    public static PublicBusinessDto From(Business b) => new() {
        Id = b.Id,
        CategoryId = b.CategoryId,
        Name = b.Name,
        Description = b.Description,
        Phone = b.Phone,
        Address = b.Address,
        CityId = b.CityId,
        DistrictId = b.DistrictId,
        NeighborhoodId = b.NeighborhoodId,
        OpenTime = b.OpenTime,
        CloseTime = b.CloseTime,
        WorkingDays = b.WorkingDays,
        Website = b.Website,
        Instagram = b.Instagram,
        Facebook = b.Facebook,
        Twitter = b.Twitter,
        VideoUrl = b.VideoUrl,
        Services = b.Services,
        Amenities = b.Amenities,
        PriceRange = b.PriceRange,
        LogoPath = b.LogoPath,
        CoverImagePath = b.CoverImagePath,
        Latitude = b.Latitude,
        Longitude = b.Longitude,
        Rating = b.Rating,
        IsPlus = b.IsPlus,
        IsActive = b.IsActive,
        IsApproved = b.IsApproved,
    };
}
