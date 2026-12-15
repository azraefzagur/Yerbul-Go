using Dapper;
using Yerbul.Infrastructure.Data;

namespace Yerbul.Web.Security;

public interface IAccountActiveValidator
{
    Task<bool> IsActiveAsync(int userId, CancellationToken cancellationToken);
}

public sealed class SqlAccountActiveValidator(IDbConnectionFactory connections) : IAccountActiveValidator
{
    public async Task<bool> IsActiveAsync(int userId, CancellationToken cancellationToken)
    {
        using var connection = connections.CreateConnection();
        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            "SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.Users WHERE Id=@UserId AND IsActive=1) THEN 1 ELSE 0 END AS bit)",
            new { UserId = userId }, cancellationToken: cancellationToken));
    }
}
