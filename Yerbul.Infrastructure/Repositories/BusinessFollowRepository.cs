using Dapper;
using Microsoft.Data.SqlClient;
using Yerbul.Domain.Entities;
using Yerbul.Domain.Interfaces;
using Yerbul.Infrastructure.Data;

namespace Yerbul.Infrastructure.Repositories;

public class BusinessFollowRepository : IBusinessFollowRepository {
    private readonly IDbConnectionFactory _factory;
    public BusinessFollowRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task<(IEnumerable<FollowedBusinessSummary> Items, int Total)> SearchAsync(string query, int page, int pageSize) {
        using var conn = _factory.CreateConnection();
        var pattern = "%" + query.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_").Replace("[", "\\[") + "%";
        const string sql = @"
            SELECT COUNT(*) FROM Businesses b
            WHERE b.IsActive = 1 AND b.IsApproved = 1
              AND b.Name COLLATE Turkish_100_CI_AS LIKE @Pattern ESCAPE '\';

            SELECT b.Id, b.Name, b.LogoPath, c.Name AS CategoryName,
                   (SELECT COUNT(*) FROM BusinessFollows f WHERE f.BusinessId = b.Id) AS FollowerCount
            FROM Businesses b
            LEFT JOIN Categories c ON c.Id = b.CategoryId
            WHERE b.IsActive = 1 AND b.IsApproved = 1
              AND b.Name COLLATE Turkish_100_CI_AS LIKE @Pattern ESCAPE '\'
            ORDER BY b.Name COLLATE Turkish_100_CI_AS, b.Id
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";
        using var results = await conn.QueryMultipleAsync(sql, new { Pattern = pattern, Offset = (page - 1) * pageSize, PageSize = pageSize });
        var total = await results.ReadSingleAsync<int>();
        var items = (await results.ReadAsync<FollowedBusinessSummary>()).ToList();
        return (items, total);
    }

    public async Task<IEnumerable<FollowedBusinessSummary>> GetFollowingAsync(int userId) {
        using var conn = _factory.CreateConnection();
        const string sql = @"
            SELECT b.Id, b.Name, b.LogoPath, c.Name AS CategoryName, f.CreatedAt AS FollowedAt,
                   (SELECT COUNT(*) FROM BusinessFollows counts WHERE counts.BusinessId = b.Id) AS FollowerCount
            FROM BusinessFollows f
            JOIN Businesses b ON b.Id = f.BusinessId
            LEFT JOIN Categories c ON c.Id = b.CategoryId
            WHERE f.UserId = @UserId AND b.IsActive = 1 AND b.IsApproved = 1
            ORDER BY f.CreatedAt DESC, f.Id DESC;";
        return await conn.QueryAsync<FollowedBusinessSummary>(sql, new { UserId = userId });
    }

    public async Task<int> GetFollowerCountAsync(int businessId) {
        using var conn = _factory.CreateConnection();
        return await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM BusinessFollows WHERE BusinessId = @BusinessId", new { BusinessId = businessId });
    }

    public async Task<bool> IsFollowingAsync(int userId, int businessId) {
        using var conn = _factory.CreateConnection();
        return await conn.ExecuteScalarAsync<bool>("SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM BusinessFollows WHERE UserId = @UserId AND BusinessId = @BusinessId) THEN 1 ELSE 0 END AS BIT)", new { UserId = userId, BusinessId = businessId });
    }

    public async Task<bool> FollowAsync(int userId, int businessId) {
        using var conn = _factory.CreateConnection();
        try {
            const string sql = @"
                INSERT INTO BusinessFollows (UserId, BusinessId)
                SELECT @UserId, b.Id FROM Businesses b
                WHERE b.Id = @BusinessId AND b.IsActive = 1 AND b.IsApproved = 1
                  AND NOT EXISTS (SELECT 1 FROM BusinessFollows f WITH (UPDLOCK, HOLDLOCK)
                                  WHERE f.UserId = @UserId AND f.BusinessId = @BusinessId);";
            return await conn.ExecuteAsync(sql, new { UserId = userId, BusinessId = businessId }) > 0;
        } catch (SqlException ex) when (ex.Number is 2601 or 2627) {
            return false;
        }
    }

    public async Task UnfollowAsync(int userId, int businessId) {
        using var conn = _factory.CreateConnection();
        await conn.ExecuteAsync("DELETE FROM BusinessFollows WHERE UserId = @UserId AND BusinessId = @BusinessId", new { UserId = userId, BusinessId = businessId });
    }
}
