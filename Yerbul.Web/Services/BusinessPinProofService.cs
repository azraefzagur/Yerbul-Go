using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;

namespace Yerbul.Web.Services;

// Binds a saveable geocode preview to the exact address and coordinates shown on the map.
public sealed class BusinessPinProofService
{
    private readonly IDataProtector _protector;

    public BusinessPinProofService(IDataProtectionProvider provider)
    {
        _protector = provider.CreateProtector("Yerbul.BusinessPinProof.v1");
    }

    public string Create(string address, int cityId, int districtId, BusinessGeocodeOutcome result)
    {
        if (result.Location is null || result.Precision is not (BusinessGeocodePrecision.Building or BusinessGeocodePrecision.Street))
            throw new ArgumentException("Only a verified building or street may be saved.", nameof(result));

        var proof = new PinProof(address.Trim(), cityId, districtId, result.Location.Latitude,
            result.Location.Longitude, DateTimeOffset.UtcNow.AddMinutes(15));
        return _protector.Protect(JsonSerializer.Serialize(proof));
    }

    public bool Matches(string? token, string? address, int? cityId, int? districtId,
        decimal? latitude, decimal? longitude)
    {
        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(address) ||
            !cityId.HasValue || !districtId.HasValue || !latitude.HasValue || !longitude.HasValue)
            return false;

        try
        {
            var proof = JsonSerializer.Deserialize<PinProof>(_protector.Unprotect(token));
            return proof is not null && proof.ExpiresAt > DateTimeOffset.UtcNow &&
                proof.Address == address.Trim() && proof.CityId == cityId && proof.DistrictId == districtId &&
                proof.Latitude == latitude && proof.Longitude == longitude;
        }
        catch (CryptographicException) { return false; }
        catch (FormatException) { return false; }
        catch (JsonException) { return false; }
    }

    private sealed record PinProof(string Address, int CityId, int DistrictId, decimal Latitude,
        decimal Longitude, DateTimeOffset ExpiresAt);
}
