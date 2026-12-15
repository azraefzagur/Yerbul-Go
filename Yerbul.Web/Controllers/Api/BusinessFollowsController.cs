using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Yerbul.Application.Services;
using Yerbul.Domain.Interfaces;

namespace Yerbul.Web.Controllers.Api;

[ApiController]
[Route("api/businesses")]
public class BusinessFollowsController : ControllerBase {
    private readonly IBusinessFollowRepository _follows;
    private readonly IBusinessRepository _businesses;
    private readonly IUserRepository _users;
    private readonly IProfileRepository _profiles;
    private readonly SubscriptionEntitlementService _subscriptions;

    public BusinessFollowsController(IBusinessFollowRepository follows, IBusinessRepository businesses,
        IUserRepository users, IProfileRepository profiles, SubscriptionEntitlementService subscriptions) {
        _follows = follows;
        _businesses = businesses;
        _users = users;
        _profiles = profiles;
        _subscriptions = subscriptions;
    }

    private async Task MarkPremiumAsync(IEnumerable<Yerbul.Domain.Entities.FollowedBusinessSummary> items) {
        var summaries = items.ToArray();
        var premiumIds = (await _subscriptions.GetActivePlusBusinessIdsAsync(
            summaries.Select(item => item.Id).ToArray(), HttpContext.RequestAborted)).ToHashSet();
        foreach (var item in summaries) item.IsPlus = premiumIds.Contains(item.Id);
    }

    private bool TryGetUserId(out int userId) => int.TryParse(
        User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value,
        out userId);

    private async Task<bool> IsEligibleFollowerAsync(int userId) {
        var user = await _users.GetByIdAsync(userId);
        var profile = await _profiles.GetByUserIdAsync(userId);
        return user is { IsActive: true, Role: "user" } && profile?.AccountType == "individual";
    }

    private async Task<bool> IsPublicBusinessAsync(int id) {
        var business = await _businesses.GetByIdAsync(id);
        return business is { IsActive: true, IsApproved: true };
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string? q, [FromQuery] int page = 1, [FromQuery] int pageSize = 12) {
        var query = q?.Trim();
        if (string.IsNullOrEmpty(query) || query.Length > 100 || page < 1 || page > 100000 || pageSize < 1)
            return BadRequest(new { message = "Geçersiz arama veya sayfa bilgisi." });
        pageSize = Math.Min(pageSize, 20);
        var (items, total) = await _follows.SearchAsync(query, page, pageSize);
        await MarkPremiumAsync(items);
        return Ok(new { items, total, page, pageSize });
    }

    [HttpGet("{id:int}/follow")]
    public async Task<IActionResult> GetFollowInfo(int id) {
        if (!await IsPublicBusinessAsync(id)) return NotFound();
        var isFollowing = false;
        var canFollow = false;
        if (User.Identity?.IsAuthenticated == true && User.IsInRole("user") && TryGetUserId(out var userId)
            && await IsEligibleFollowerAsync(userId)) {
            canFollow = true;
            isFollowing = await _follows.IsFollowingAsync(userId, id);
        }
        return Ok(new { followerCount = await _follows.GetFollowerCountAsync(id), isFollowing,
            canFollow, authenticated = User.Identity?.IsAuthenticated == true });
    }

    [Authorize(Roles = "user")]
    [HttpPost("{id:int}/follow")]
    public async Task<IActionResult> Follow(int id) {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        if (!await IsEligibleFollowerAsync(userId)) return Forbid();
        if (!await IsPublicBusinessAsync(id)) return NotFound();
        await _follows.FollowAsync(userId, id);
        var isFollowing = await _follows.IsFollowingAsync(userId, id);
        if (!isFollowing) return Conflict(new { message = "İşletme takip edilemedi." });
        return Ok(new {
            followerCount = await _follows.GetFollowerCountAsync(id),
            isFollowing
        });
    }

    [Authorize(Roles = "user")]
    [HttpDelete("{id:int}/follow")]
    public async Task<IActionResult> Unfollow(int id) {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        if (!await IsEligibleFollowerAsync(userId)) return Forbid();
        await _follows.UnfollowAsync(userId, id);
        return Ok(new {
            followerCount = await _follows.GetFollowerCountAsync(id),
            isFollowing = await _follows.IsFollowingAsync(userId, id)
        });
    }

    [Authorize(Roles = "user")]
    [HttpGet("following/me")]
    public async Task<IActionResult> GetMyFollowing() {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        if (!await IsEligibleFollowerAsync(userId)) return Forbid();
        var items = (await _follows.GetFollowingAsync(userId)).ToArray();
        await MarkPremiumAsync(items);
        return Ok(items);
    }

    [Authorize(Roles = "business_owner")]
    [HttpGet("me/follower-count")]
    public async Task<IActionResult> GetMyFollowerCount() {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var user = await _users.GetByIdAsync(userId);
        if (user is not { IsActive: true, Role: "business_owner" }) return Forbid();
        var business = await _businesses.GetByOwnerIdAsync(userId);
        if (business == null) return NotFound();
        return Ok(new { followerCount = await _follows.GetFollowerCountAsync(business.Id) });
    }
}
