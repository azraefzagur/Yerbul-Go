using System.Security.Cryptography;
using Microsoft.Extensions.Caching.Memory;

namespace Yerbul.Web.Services;

public sealed record YeriRadiusSearchContext(
    string Token,
    int UserId,
    string? CategoryTerm,
    string? ProductTerm,
    bool CampaignOnly,
    decimal? BudgetAmount,
    string? BudgetCurrency,
    bool OpenNow,
    decimal UserLat,
    decimal UserLng,
    decimal RadiusKm);

public sealed class YeriRadiusSearchContextStore
{
    private readonly IMemoryCache _cache;
    private readonly object _gate = new();
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

    public YeriRadiusSearchContextStore(IMemoryCache cache) => _cache = cache;

    private static string Key(int userId) => $"yeri-radius-search:{userId}";

    public void Clear(int userId)
    {
        if (userId <= 0) return;
        lock (_gate) _cache.Remove(Key(userId));
    }

    public string Save(int userId, string? categoryTerm, string? productTerm,
        bool campaignOnly, decimal? budgetAmount, string? budgetCurrency, bool openNow,
        decimal userLat, decimal userLng, decimal radiusKm)
    {
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var context = new YeriRadiusSearchContext(token, userId, categoryTerm, productTerm,
            campaignOnly, budgetAmount, budgetCurrency, openNow, userLat, userLng, radiusKm);
        lock (_gate) _cache.Set(Key(userId), context, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = Lifetime
        });
        return token;
    }

    public bool TryConsume(int userId, string? token, decimal nextRadiusKm,
        decimal? userLat, decimal? userLng, out YeriRadiusSearchContext? context)
    {
        context = null;
        if (userId <= 0 || string.IsNullOrWhiteSpace(token) ||
            userLat is null || userLng is null) return false;
        lock (_gate)
        {
            if (!_cache.TryGetValue(Key(userId), out YeriRadiusSearchContext? current) || current is null ||
                current.UserId != userId || !string.Equals(current.Token, token, StringComparison.Ordinal) ||
                current.UserLat != userLat || current.UserLng != userLng ||
                nextRadiusKm != current.RadiusKm + 5m || nextRadiusKm > 25m)
                return false;

            _cache.Remove(Key(userId));
            context = current;
            return true;
        }
    }

    public decimal? GetNextRadius(int userId, string? token, decimal? userLat, decimal? userLng)
    {
        if (userId <= 0 || string.IsNullOrWhiteSpace(token) || userLat is null || userLng is null)
            return null;
        lock (_gate)
        {
            if (!_cache.TryGetValue(Key(userId), out YeriRadiusSearchContext? current) || current is null ||
                current.UserId != userId || !string.Equals(current.Token, token, StringComparison.Ordinal) ||
                current.UserLat != userLat || current.UserLng != userLng || current.RadiusKm >= 25m)
                return null;
            return current.RadiusKm + 5m;
        }
    }
}
