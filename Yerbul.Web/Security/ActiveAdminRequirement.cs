using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Yerbul.Infrastructure.Data;

namespace Yerbul.Web.Security;

public sealed class ActiveAdminRequirement : IAuthorizationRequirement { }

public sealed class ActiveAdminHandler : AuthorizationHandler<ActiveAdminRequirement> {
    private readonly IDbConnectionFactory _factory;
    public ActiveAdminHandler(IDbConnectionFactory factory) => _factory = factory;

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, ActiveAdminRequirement requirement) {
        if (context.User.Identity?.IsAuthenticated != true || !context.User.IsInRole("admin")) return;
        var idClaim = context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? context.User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!int.TryParse(idClaim, out var userId)) return;

        using var connection = _factory.CreateConnection();
        var isActiveAdmin = await connection.ExecuteScalarAsync<bool>(
            @"SELECT CAST(CASE WHEN EXISTS (
                SELECT 1 FROM dbo.Users WHERE Id = @UserId AND Role = 'admin' AND IsActive = 1
            ) THEN 1 ELSE 0 END AS bit)", new { UserId = userId });
        if (isActiveAdmin) context.Succeed(requirement);
    }
}
