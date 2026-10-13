using System.Data;
using Dapper;
using Yerbul.Domain.Entities;
using Yerbul.Domain.Interfaces;
using Yerbul.Infrastructure.Data;

namespace Yerbul.Infrastructure.Repositories;

public sealed class AdminBusinessRepository : IAdminBusinessRepository {
    private readonly IDbConnectionFactory _factory;
    public AdminBusinessRepository(IDbConnectionFactory factory) => _factory = factory;

    private const string StatusExpression = @"CASE WHEN b.IsApproved = 1 THEN 'approved'
        WHEN NULLIF(LTRIM(RTRIM(b.RejectionReason)), '') IS NOT NULL THEN 'rejected'
        ELSE 'pending' END";

    public async Task<IEnumerable<AdminBusinessApplication>> GetApplicationsAsync(string status) {
        using var connection = _factory.CreateConnection();
        var sql = $@"SELECT b.Id, b.Name, c.Name AS CategoryName, u.Email AS OwnerEmail,
                b.IsActive, b.CreatedAt, b.RejectionReason, {StatusExpression} AS Status
            FROM dbo.Businesses b
            JOIN dbo.Users u ON u.Id = b.OwnerUserId
            LEFT JOIN dbo.Categories c ON c.Id = b.CategoryId
            WHERE {StatusExpression} = @Status
            ORDER BY b.CreatedAt DESC, b.Id DESC";
        return await connection.QueryAsync<AdminBusinessApplication>(sql, new { Status = status });
    }

    public async Task<AdminBusinessApplication?> GetApplicationAsync(int businessId) {
        using var connection = _factory.CreateConnection();
        var sql = $@"SELECT b.Id, b.Name, b.Description, c.Name AS CategoryName,
                u.Email AS OwnerEmail, p.FullName AS OwnerName, b.Phone, b.Address,
                city.Name AS CityName, district.Name AS DistrictName,
                p.TaxNumber, p.TaxOffice, b.RejectionReason, b.IsActive, b.CreatedAt,
                {StatusExpression} AS Status
            FROM dbo.Businesses b
            JOIN dbo.Users u ON u.Id = b.OwnerUserId
            LEFT JOIN dbo.Profiles p ON p.UserId = b.OwnerUserId
            LEFT JOIN dbo.Categories c ON c.Id = b.CategoryId
            LEFT JOIN dbo.Cities city ON city.Id = b.CityId
            LEFT JOIN dbo.Districts district ON district.Id = b.DistrictId
            WHERE b.Id = @BusinessId";
        return await connection.QuerySingleOrDefaultAsync<AdminBusinessApplication>(sql, new { BusinessId = businessId });
    }

    public async Task<AdminBusinessCounts> GetCountsAsync() {
        using var connection = _factory.CreateConnection();
        var sql = $@"SELECT
                COALESCE(SUM(CASE WHEN {StatusExpression} = 'pending' THEN 1 ELSE 0 END), 0) AS Pending,
                COALESCE(SUM(CASE WHEN {StatusExpression} = 'approved' THEN 1 ELSE 0 END), 0) AS Approved,
                COALESCE(SUM(CASE WHEN {StatusExpression} = 'rejected' THEN 1 ELSE 0 END), 0) AS Rejected
            FROM dbo.Businesses b";
        return await connection.QuerySingleAsync<AdminBusinessCounts>(sql);
    }

    public async Task<IEnumerable<AdminBusinessDecision>> GetDecisionsAsync(int businessId) {
        using var connection = _factory.CreateConnection();
        return await connection.QueryAsync<AdminBusinessDecision>(
            @"SELECT Id, BusinessId, AdminUserId, Decision, Reason, DecisionAtUtc
              FROM dbo.AdminBusinessDecisions WHERE BusinessId = @BusinessId ORDER BY DecisionAtUtc DESC, Id DESC",
            new { BusinessId = businessId });
    }

    public async Task<bool> DecideAsync(int businessId, int adminUserId, string decision, string? reason) {
        if (decision != "approved" && decision != "rejected") throw new ArgumentException("Invalid decision", nameof(decision));
        if (decision == "rejected" && string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Reason required", nameof(reason));
        reason = decision == "rejected" ? reason!.Trim() : null;
        using var connection = _factory.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction(IsolationLevel.ReadCommitted);
        try {
            var isCurrentAdmin = await connection.ExecuteScalarAsync<bool>(
                @"SELECT CAST(CASE WHEN EXISTS (
                    SELECT 1 FROM dbo.Users WITH (UPDLOCK, HOLDLOCK)
                    WHERE Id = @AdminUserId AND Role = 'admin' AND IsActive = 1
                ) THEN 1 ELSE 0 END AS bit)",
                new { AdminUserId = adminUserId }, transaction);
            if (!isCurrentAdmin) throw new UnauthorizedAccessException("Admin account is no longer active.");

            var updated = await connection.ExecuteAsync(
                @"UPDATE dbo.Businesses
                  SET IsApproved = @IsApproved, RejectionReason = @Reason, UpdatedAt = SYSUTCDATETIME()
                  WHERE Id = @BusinessId AND IsApproved = 0
                    AND NULLIF(LTRIM(RTRIM(RejectionReason)), '') IS NULL",
                new { BusinessId = businessId, IsApproved = decision == "approved", Reason = reason }, transaction);
            if (updated != 1) {
                transaction.Rollback();
                return false;
            }

            await connection.ExecuteAsync(
                @"INSERT INTO dbo.AdminBusinessDecisions (BusinessId, AdminUserId, Decision, Reason, DecisionAtUtc)
                  VALUES (@BusinessId, @AdminUserId, @Decision, @Reason, SYSUTCDATETIME())",
                new { BusinessId = businessId, AdminUserId = adminUserId, Decision = decision, Reason = reason }, transaction);
            transaction.Commit();
            return true;
        } catch {
            try { transaction.Rollback(); } catch { /* A failed transaction may already be rolled back. */ }
            throw;
        }
    }
}
