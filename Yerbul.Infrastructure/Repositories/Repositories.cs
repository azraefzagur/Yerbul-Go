using System.Data;
using Dapper;
using Yerbul.Domain.Entities;
using Yerbul.Domain.Interfaces;
using Yerbul.Infrastructure.Data;

namespace Yerbul.Infrastructure.Repositories;

public class UserRepository : IUserRepository {
    private readonly IDbConnectionFactory _factory;
    public UserRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task<User?> GetByIdAsync(int id) {
        using var conn = _factory.CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<User>("SELECT * FROM Users WHERE Id = @Id", new { Id = id });
    }

    public async Task<User?> GetByEmailAsync(string email) {
        using var conn = _factory.CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<User>("SELECT * FROM Users WHERE Email = @Email", new { Email = email });
    }

    public async Task<int> AddAsync(User user) {
        using var conn = _factory.CreateConnection();
        var sql = @"INSERT INTO Users (Email, PasswordHash, Role, PreferredLang, EmailConfirmed, IsActive, CreatedAt, UpdatedAt)
                    OUTPUT INSERTED.Id
                    VALUES (@Email, @PasswordHash, @Role, @PreferredLang, @EmailConfirmed, @IsActive, @CreatedAt, @UpdatedAt)";
        return await conn.QuerySingleAsync<int>(sql, user);
    }

    public async Task UpdateAsync(User user) {
        using var conn = _factory.CreateConnection();
        var sql = @"UPDATE Users SET Email = @Email, Role = @Role, PreferredLang = @PreferredLang,
                    EmailConfirmed = @EmailConfirmed, IsActive = @IsActive, UpdatedAt = @UpdatedAt
                    WHERE Id = @Id";
        await conn.ExecuteAsync(sql, user);
    }
}

public class BusinessRepository : IBusinessRepository {
    private readonly IDbConnectionFactory _factory;
    public BusinessRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task<Business?> GetByIdAsync(int id) {
        using var conn = _factory.CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<Business>("SELECT * FROM Businesses WHERE Id = @Id", new { Id = id });
    }

    public async Task<Business?> GetByOwnerIdAsync(int ownerUserId) {
        using var conn = _factory.CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<Business>("SELECT * FROM Businesses WHERE OwnerUserId = @OwnerUserId", new { OwnerUserId = ownerUserId });
    }

    public async Task<IEnumerable<Business>> GetAllActiveAsync(int? cityId, int? districtId, int? categoryId = null, string? search = null) {
        using var conn = _factory.CreateConnection();
        var sql = "SELECT * FROM Businesses WHERE IsActive = 1 AND IsApproved = 1";
        if (cityId.HasValue) sql += " AND CityId = @CityId";
        if (districtId.HasValue) sql += " AND DistrictId = @DistrictId";
        if (categoryId.HasValue) sql += " AND CategoryId = @CategoryId";
        if (!string.IsNullOrEmpty(search)) sql += " AND (Name LIKE '%' + @Search + '%' OR Description LIKE '%' + @Search + '%')";
        return await conn.QueryAsync<Business>(sql, new { CityId = cityId, DistrictId = districtId, CategoryId = categoryId, Search = search });
    }

    public async Task<int> AddAsync(Business business) {
        using var conn = _factory.CreateConnection();
        var sql = @"INSERT INTO Businesses (OwnerUserId, CategoryId, Name, Description, OriginalLang, Phone, Address, CityId, DistrictId, NeighborhoodId, IsApproved, IsActive, CreatedAt, UpdatedAt)
                    OUTPUT INSERTED.Id
                    VALUES (@OwnerUserId, @CategoryId, @Name, @Description, @OriginalLang, @Phone, @Address, @CityId, @DistrictId, @NeighborhoodId, @IsApproved, @IsActive, @CreatedAt, @UpdatedAt)";
        return await conn.QuerySingleAsync<int>(sql, business);
    }

    public async Task UpdateAsync(Business business) {
        using var conn = _factory.CreateConnection();
        var sql = @"UPDATE Businesses SET 
                    Name = @Name, Description = @Description, Phone = @Phone,
                    CategoryId = @CategoryId, Address = @Address,
                    CityId = @CityId, DistrictId = @DistrictId, NeighborhoodId = @NeighborhoodId,
                    Latitude = @Latitude, Longitude = @Longitude,
                    OpenTime = @OpenTime, CloseTime = @CloseTime,
                    LogoPath = @LogoPath, CoverImagePath = @CoverImagePath,
                    IsApproved = @IsApproved, IsActive = @IsActive, UpdatedAt = @UpdatedAt
                    WHERE Id = @Id";
        await conn.ExecuteAsync(sql, business);
    }

    public async Task DeleteAsync(int id) {
        using var conn = _factory.CreateConnection();
        await conn.ExecuteAsync("DELETE FROM Businesses WHERE Id = @Id", new { Id = id });
    }
}

public class LocationRepository : ILocationRepository {
    private readonly IDbConnectionFactory _factory;
    public LocationRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task<IEnumerable<City>> GetCitiesAsync() {
        using var conn = _factory.CreateConnection();
        return await conn.QueryAsync<City>("SELECT * FROM Cities ORDER BY SortOrder ASC, Name ASC");
    }

    public async Task<IEnumerable<District>> GetDistrictsByCityAsync(int cityId) {
        using var conn = _factory.CreateConnection();
        return await conn.QueryAsync<District>("SELECT * FROM Districts WHERE CityId = @CityId ORDER BY Name ASC", new { CityId = cityId });
    }

        public async Task<IEnumerable<TaxOffice>> GetTaxOfficesByCityAsync(int cityId) {
        using var conn = _factory.CreateConnection();
        return await conn.QueryAsync<TaxOffice>("SELECT * FROM TaxOffices WHERE CityId = @CityId AND IsActive = 1 ORDER BY Name ASC", new { CityId = cityId });
    }

    public async Task<IEnumerable<Neighborhood>> GetNeighborhoodsByDistrictAsync(int districtId) {
        using var conn = _factory.CreateConnection();
        return await conn.QueryAsync<Neighborhood>("SELECT * FROM Neighborhoods WHERE DistrictId = @DistrictId ORDER BY Name ASC", new { DistrictId = districtId });
    }
}

public class TranslationQueueRepository : ITranslationQueueRepository {
    private readonly IDbConnectionFactory _factory;
    public TranslationQueueRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task<IEnumerable<TranslationQueue>> GetPendingAsync(int limit) {
        using var conn = _factory.CreateConnection();
        return await conn.QueryAsync<TranslationQueue>(
            @"SELECT TOP (@Limit) *
              FROM TranslationQueue
              WHERE Status = 'pending'
              ORDER BY CreatedAt ASC",
            new { Limit = limit });
    }

    public async Task AddAsync(TranslationQueue queue) {
        using var conn = _factory.CreateConnection();
        await conn.ExecuteAsync(
            @"INSERT INTO TranslationQueue
                (EntityType, EntityId, FieldName, SourceLang, TargetLang, SourceText, Status, RetryCount, ErrorMessage, CreatedAt, ProcessedAt)
              VALUES
                (@EntityType, @EntityId, @FieldName, @SourceLang, @TargetLang, @SourceText, @Status, @RetryCount, @ErrorMessage, @CreatedAt, @ProcessedAt)",
            queue);
    }

    public async Task UpdateStatusAsync(int id, string status, string? errorMessage = null) {
        using var conn = _factory.CreateConnection();
        await conn.ExecuteAsync(
            @"UPDATE TranslationQueue
              SET Status = @Status,
                  ErrorMessage = @ErrorMessage,
                  ProcessedAt = CASE WHEN @Status IN ('completed', 'failed') THEN GETUTCDATE() ELSE ProcessedAt END
              WHERE Id = @Id",
            new { Id = id, Status = status, ErrorMessage = errorMessage });
    }
}

public class ContentTranslationRepository : IContentTranslationRepository {
    private readonly IDbConnectionFactory _factory;
    public ContentTranslationRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task<ContentTranslation?> GetTranslationAsync(string entityType, int entityId, string fieldName, string langCode) {
        using var conn = _factory.CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<ContentTranslation>(
            @"SELECT *
              FROM ContentTranslations
              WHERE EntityType = @EntityType
                AND EntityId = @EntityId
                AND FieldName = @FieldName
                AND LanguageCode = @LanguageCode",
            new { EntityType = entityType, EntityId = entityId, FieldName = fieldName, LanguageCode = langCode });
    }

    public async Task UpsertAsync(ContentTranslation translation) {
        using var conn = _factory.CreateConnection();
        await conn.ExecuteAsync(
            @"MERGE ContentTranslations AS target
              USING (SELECT @EntityType AS EntityType, @EntityId AS EntityId, @FieldName AS FieldName, @LanguageCode AS LanguageCode) AS source
              ON target.EntityType = source.EntityType
                 AND target.EntityId = source.EntityId
                 AND target.FieldName = source.FieldName
                 AND target.LanguageCode = source.LanguageCode
              WHEN MATCHED THEN
                UPDATE SET OriginalLang = @OriginalLang,
                           TranslatedText = @TranslatedText,
                           IsAutoTranslated = @IsAutoTranslated,
                           UpdatedAt = GETUTCDATE()
              WHEN NOT MATCHED THEN
                INSERT (EntityType, EntityId, FieldName, LanguageCode, OriginalLang, TranslatedText, IsAutoTranslated, CreatedAt, UpdatedAt)
                VALUES (@EntityType, @EntityId, @FieldName, @LanguageCode, @OriginalLang, @TranslatedText, @IsAutoTranslated, @CreatedAt, @UpdatedAt);",
            translation);
    }
}

public class ReviewRepository : IReviewRepository {
    private readonly IDbConnectionFactory _factory;
    public ReviewRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task<IEnumerable<Review>> GetByBusinessIdAsync(int businessId) {
        using var conn = _factory.CreateConnection();
        return await conn.QueryAsync<Review>(
            "SELECT * FROM Reviews WHERE BusinessId = @BusinessId ORDER BY CreatedAt DESC",
            new { BusinessId = businessId });
    }

    public async Task<int> AddAsync(Review review) {
        using var conn = _factory.CreateConnection();
        return await conn.QuerySingleAsync<int>(
            @"INSERT INTO Reviews (UserId, BusinessId, Comment, OriginalLang, IsApproved, CreatedAt, UpdatedAt)
              OUTPUT INSERTED.Id
              VALUES (@UserId, @BusinessId, @Comment, @OriginalLang, @IsApproved, @CreatedAt, @UpdatedAt)",
            review);
    }

    public async Task UpdateStatusAsync(int id, bool isApproved) {
        using var conn = _factory.CreateConnection();
        await conn.ExecuteAsync(
            "UPDATE Reviews SET IsApproved = @IsApproved, UpdatedAt = GETUTCDATE() WHERE Id = @Id",
            new { Id = id, IsApproved = isApproved });
    }
}

public class AIScoreRepository : IAIScoreRepository {
    private readonly IDbConnectionFactory _factory;
    public AIScoreRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task<BusinessAIScore?> GetByBusinessIdAsync(int businessId) {
        using var conn = _factory.CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<BusinessAIScore>(
            "SELECT * FROM BusinessAIScores WHERE BusinessId = @BusinessId",
            new { BusinessId = businessId });
    }

    public async Task UpsertAsync(BusinessAIScore score) {
        using var conn = _factory.CreateConnection();
        await conn.ExecuteAsync(
            @"MERGE BusinessAIScores AS target
              USING (SELECT @BusinessId AS BusinessId) AS source
              ON target.BusinessId = source.BusinessId
              WHEN MATCHED THEN
                UPDATE SET TotalReviewCount = @TotalReviewCount,
                           AnalyzedReviewCount = @AnalyzedReviewCount,
                           OverallAIScore = @OverallAIScore,
                           AvgServiceScore = @AvgServiceScore,
                           AvgCleanlinessScore = @AvgCleanlinessScore,
                           AvgPriceScore = @AvgPriceScore,
                           AvgAmbianceScore = @AvgAmbianceScore,
                           AvgFoodScore = @AvgFoodScore,
                           PositiveCount = @PositiveCount,
                           NeutralCount = @NeutralCount,
                           NegativeCount = @NegativeCount,
                           AIProfileSummary = @AIProfileSummary,
                           LastCalculatedAt = @LastCalculatedAt,
                           AIModelVersion = @AIModelVersion
              WHEN NOT MATCHED THEN
                INSERT (BusinessId, TotalReviewCount, AnalyzedReviewCount, OverallAIScore, AvgServiceScore, AvgCleanlinessScore,
                        AvgPriceScore, AvgAmbianceScore, AvgFoodScore, PositiveCount, NeutralCount, NegativeCount,
                        AIProfileSummary, LastCalculatedAt, AIModelVersion)
                VALUES (@BusinessId, @TotalReviewCount, @AnalyzedReviewCount, @OverallAIScore, @AvgServiceScore, @AvgCleanlinessScore,
                        @AvgPriceScore, @AvgAmbianceScore, @AvgFoodScore, @PositiveCount, @NeutralCount, @NegativeCount,
                        @AIProfileSummary, @LastCalculatedAt, @AIModelVersion);",
            score);
    }
}

public class ProfileRepository : IProfileRepository {
    private readonly IDbConnectionFactory _factory;
    public ProfileRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task<Profile?> GetByUserIdAsync(int userId) {
        using var conn = _factory.CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<Profile>(
            "SELECT * FROM Profiles WHERE UserId = @UserId", 
            new { UserId = userId });
    }

    public async Task<int> AddAsync(Profile profile) {
        using var conn = _factory.CreateConnection();
        var sql = @"INSERT INTO Profiles (UserId, MembershipNumber, AccountType, FullName, Phone, City, District, TaxNumber, TaxOffice, TaxCity, TcKimlikNo, BusinessType, Preferences, CreatedAt, UpdatedAt)
                    OUTPUT INSERTED.Id
                    VALUES (@UserId, NEXT VALUE FOR seq_MembershipNumber, @AccountType, @FullName, @Phone, @City, @District, @TaxNumber, @TaxOffice, @TaxCity, @TcKimlikNo, @BusinessType, @Preferences, @CreatedAt, @UpdatedAt)";
        return await conn.QuerySingleAsync<int>(sql, profile);
    }

    public async Task UpdateAsync(Profile profile) {
        using var conn = _factory.CreateConnection();
        var sql = @"UPDATE Profiles SET AccountType = @AccountType, FullName = @FullName, Phone = @Phone, City = @City, District = @District,
                    TaxNumber = @TaxNumber, TaxOffice = @TaxOffice, TaxCity = @TaxCity, TcKimlikNo = @TcKimlikNo, BusinessType = @BusinessType,
                    Preferences = @Preferences, UpdatedAt = @UpdatedAt
                    WHERE Id = @Id";
        await conn.ExecuteAsync(sql, profile);
    }
}
