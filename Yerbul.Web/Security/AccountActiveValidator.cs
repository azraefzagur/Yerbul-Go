using Dapper;
using Yerbul.Infrastructure.Data;

namespace Yerbul.Web.Security;

public interface IAccountActiveValidator
{
    /// <summary>
    /// True when the account is active and <paramref name="securityStamp"/> (the
    /// token's <c>security_stamp</c> claim) still matches the stored stamp.
    /// A password change or reset rotates the stamp, which rejects older tokens.
    /// </summary>
    Task<bool> IsActiveAsync(int userId, string? securityStamp, CancellationToken cancellationToken);
}

public sealed class SqlAccountActiveValidator(IDbConnectionFactory connections) : IAccountActiveValidator
{
    public const string SecurityStampClaim = "security_stamp";

    public async Task<bool> IsActiveAsync(int userId, string? securityStamp, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(securityStamp, out var stamp)) return false;
        using var connection = connections.CreateConnection();
        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            "SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.Users WHERE Id=@UserId AND IsActive=1 AND SecurityStamp=@Stamp) THEN 1 ELSE 0 END AS bit)",
            new { UserId = userId, Stamp = stamp }, cancellationToken: cancellationToken));
    }
}
