using System.Data;
using Dapper;
using Yerbul.Domain;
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
        var sql = @"INSERT INTO Users (Email, PasswordHash, Role, PreferredLang, EmailConfirmed, IsActive, CreatedAt, UpdatedAt, SecurityStamp)
                    OUTPUT INSERTED.Id
                    VALUES (@Email, @PasswordHash, @Role, @PreferredLang, @EmailConfirmed, @IsActive, @CreatedAt, @UpdatedAt, @SecurityStamp)";
        return await conn.QuerySingleAsync<int>(sql, user);
    }

    public async Task UpdateAsync(User user) {
        using var conn = _factory.CreateConnection();
        var sql = @"UPDATE Users SET Email = @Email, Role = @Role, PreferredLang = @PreferredLang,
                    EmailConfirmed = @EmailConfirmed, IsActive = @IsActive, UpdatedAt = @UpdatedAt
                    WHERE Id = @Id";
        await conn.ExecuteAsync(sql, user);
    }

    public async Task<bool> UpdatePasswordHashAsync(int userId, string expectedHash, string newHash, Guid newSecurityStamp) {
        using var conn = _factory.CreateConnection();
        // Rotating the stamp signs out every other session holding the old password.
        var affected = await conn.ExecuteAsync(
            @"UPDATE Users SET PasswordHash = @NewHash, SecurityStamp = @NewStamp, UpdatedAt = SYSUTCDATETIME()
              WHERE Id = @UserId AND IsActive = 1
                AND PasswordHash COLLATE Latin1_General_100_BIN2 = @ExpectedHash",
            new { UserId = userId, ExpectedHash = expectedHash, NewHash = newHash, NewStamp = newSecurityStamp });
        return affected == 1;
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
        var sql = @"INSERT INTO Businesses (OwnerUserId, CategoryId, Name, Description, OriginalLang, Phone, Address, CityId, DistrictId, NeighborhoodId, Latitude, Longitude, IsApproved, IsActive, CreatedAt, UpdatedAt)
                    OUTPUT INSERTED.Id
                    VALUES (@OwnerUserId, @CategoryId, @Name, @Description, @OriginalLang, @Phone, @Address, @CityId, @DistrictId, @NeighborhoodId, @Latitude, @Longitude, @IsApproved, @IsActive, @CreatedAt, @UpdatedAt)";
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
                    UpdatedAt = @UpdatedAt
                    WHERE Id = @Id";
        await conn.ExecuteAsync(sql, business);
    }

    public async Task<bool> UpdateIfUnchangedAsync(Business business, Business original) {
        using var conn = _factory.CreateConnection();
        const string sql = @"UPDATE Businesses SET
                    Name = @Name, Phone = @Phone, CategoryId = @CategoryId, Address = @Address,
                    CityId = @CityId, DistrictId = @DistrictId, NeighborhoodId = @NeighborhoodId,
                    Latitude = @Latitude, Longitude = @Longitude,
                    OpenTime = @OpenTime, CloseTime = @CloseTime, UpdatedAt = @UpdatedAt
                    WHERE Id = @Id AND OwnerUserId = @OwnerUserId
                      AND UpdatedAt = @OriginalUpdatedAt
                      AND (Address = @OriginalAddress OR (Address IS NULL AND @OriginalAddress IS NULL))
                      AND (CityId = @OriginalCityId OR (CityId IS NULL AND @OriginalCityId IS NULL))
                      AND (DistrictId = @OriginalDistrictId OR (DistrictId IS NULL AND @OriginalDistrictId IS NULL))
                      AND (NeighborhoodId = @OriginalNeighborhoodId OR (NeighborhoodId IS NULL AND @OriginalNeighborhoodId IS NULL))
                      AND (Latitude = @OriginalLatitude OR (Latitude IS NULL AND @OriginalLatitude IS NULL))
                      AND (Longitude = @OriginalLongitude OR (Longitude IS NULL AND @OriginalLongitude IS NULL))";
        var parameters = new DynamicParameters(new {
            business.Id, business.OwnerUserId, business.Name, business.Phone, business.CategoryId,
            business.Address, business.CityId, business.DistrictId, business.NeighborhoodId,
            business.Latitude, business.Longitude, business.OpenTime, business.CloseTime,
            OriginalAddress = original.Address,
            OriginalCityId = original.CityId, OriginalDistrictId = original.DistrictId,
            OriginalNeighborhoodId = original.NeighborhoodId,
            OriginalLatitude = original.Latitude, OriginalLongitude = original.Longitude
        });
        parameters.Add("UpdatedAt", business.UpdatedAt, DbType.DateTime2);
        parameters.Add("OriginalUpdatedAt", original.UpdatedAt, DbType.DateTime2);
        var changed = await conn.ExecuteAsync(sql, parameters);
        return changed == 1;
    }

    public async Task<DateTime?> UpdateImageAsync(int id, string type, string path) {
        using var conn = _factory.CreateConnection();
        var column = type == "logo" ? "LogoPath" : "CoverImagePath";
        return await conn.QuerySingleOrDefaultAsync<DateTime?>(
            $"UPDATE Businesses SET {column} = @Path, UpdatedAt = GETUTCDATE() OUTPUT INSERTED.UpdatedAt WHERE Id = @Id",
            new { Id = id, Path = path });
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
        var sql = @"INSERT INTO Profiles (UserId, MembershipNumber, AccountType, FullName, Phone, City, District, TaxNumber, TaxOffice, TaxCity, TcKimlikNo, BusinessType, Preferences, AvatarKey, CreatedAt, UpdatedAt)
                    OUTPUT INSERTED.Id
                    VALUES (@UserId, NEXT VALUE FOR seq_MembershipNumber, @AccountType, @FullName, @Phone, @City, @District, @TaxNumber, @TaxOffice, @TaxCity, @TcKimlikNo, @BusinessType, @Preferences, @AvatarKey, @CreatedAt, @UpdatedAt)";
        return await conn.QuerySingleAsync<int>(sql, profile);
    }

    public async Task UpdateAsync(Profile profile) {
        using var conn = _factory.CreateConnection();
        var sql = @"UPDATE Profiles SET AccountType = @AccountType, FullName = @FullName, Phone = @Phone, City = @City, District = @District,
                    TaxNumber = @TaxNumber, TaxOffice = @TaxOffice, TaxCity = @TaxCity, TcKimlikNo = @TcKimlikNo, BusinessType = @BusinessType,
                    Preferences = @Preferences, AvatarKey = @AvatarKey, UpdatedAt = @UpdatedAt
                    WHERE Id = @Id";
        await conn.ExecuteAsync(sql, profile);
    }
}

public class MenuRepository : IMenuRepository {
    private readonly IDbConnectionFactory _factory;
    public MenuRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task<bool> ReorderCategoriesAsync(int businessId, IReadOnlyList<int> categoryIds) {
        using var conn = _factory.CreateConnection();
        conn.Open();
        using var transaction = conn.BeginTransaction(System.Data.IsolationLevel.Serializable);
        var existing = (await conn.QueryAsync<int>(
            "SELECT Id FROM MenuCategories WITH (UPDLOCK, HOLDLOCK) WHERE BusinessId = @BusinessId",
            new { BusinessId = businessId }, transaction)).ToHashSet();
        if (existing.Count != categoryIds.Count || categoryIds.Distinct().Count() != existing.Count ||
            categoryIds.Any(id => !existing.Contains(id))) return false;
        for (var index = 0; index < categoryIds.Count; index++)
            await conn.ExecuteAsync(
                "UPDATE MenuCategories SET SortOrder = @SortOrder, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND BusinessId = @BusinessId",
                new { Id = categoryIds[index], BusinessId = businessId, SortOrder = index }, transaction);
        transaction.Commit();
        return true;
    }

    public async Task<IEnumerable<MenuCategory>> GetCategoriesByBusinessIdAsync(int businessId) {
        using var conn = _factory.CreateConnection();
        return await conn.QueryAsync<MenuCategory>(
            "SELECT * FROM MenuCategories WHERE BusinessId = @BusinessId ORDER BY SortOrder ASC, Name ASC", 
            new { BusinessId = businessId });
    }

    public async Task<MenuCategory?> GetCategoryByIdAsync(int id, int businessId) {
        using var conn = _factory.CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<MenuCategory>(
            "SELECT * FROM MenuCategories WHERE Id = @Id AND BusinessId = @BusinessId",
            new { Id = id, BusinessId = businessId });
    }

    public async Task<int> CreateCategoryAsync(MenuCategory category) {
        using var conn = _factory.CreateConnection();
        conn.Open();
        using var transaction = conn.BeginTransaction(System.Data.IsolationLevel.Serializable);
        var sql = @"INSERT INTO MenuCategories (BusinessId, Name, ImageUrl, SortOrder, IsActive, CreatedAt, UpdatedAt)
                    OUTPUT INSERTED.Id
                    SELECT @BusinessId, @Name, @ImageUrl, COALESCE(MAX(SortOrder), -1) + 1,
                           @IsActive, @CreatedAt, @UpdatedAt
                    FROM MenuCategories WITH (UPDLOCK, HOLDLOCK) WHERE BusinessId = @BusinessId";
        var id = await conn.QuerySingleAsync<int>(sql, category, transaction);
        transaction.Commit();
        return id;
    }

    public async Task UpdateCategoryAsync(MenuCategory category) {
        using var conn = _factory.CreateConnection();
        var sql = @"UPDATE MenuCategories SET Name = @Name, ImageUrl = @ImageUrl, SortOrder = @SortOrder, IsActive = @IsActive, UpdatedAt = @UpdatedAt
                    WHERE Id = @Id AND BusinessId = @BusinessId";
        await conn.ExecuteAsync(sql, category);
    }

    public async Task DeleteCategoryAsync(int id, int businessId) {
        using var conn = _factory.CreateConnection();
        await conn.ExecuteAsync("DELETE FROM MenuCategories WHERE Id = @Id AND BusinessId = @BusinessId", new { Id = id, BusinessId = businessId });
    }

    public async Task<IEnumerable<MenuItem>> GetItemsByCategoryIdAsync(int categoryId, int businessId) {
        using var conn = _factory.CreateConnection();
        return await conn.QueryAsync<MenuItem>(
            "SELECT * FROM MenuItems WHERE CategoryId = @CategoryId AND BusinessId = @BusinessId ORDER BY SortOrder ASC, Name ASC",
            new { CategoryId = categoryId, BusinessId = businessId });
    }

    public async Task<IEnumerable<MenuItem>> GetRecentItemsAsync(int businessId, int limit) {
        using var conn = _factory.CreateConnection();
        return await conn.QueryAsync<MenuItem>(
            "SELECT TOP (@Limit) * FROM MenuItems WHERE BusinessId = @BusinessId ORDER BY CreatedAt DESC",
            new { BusinessId = businessId, Limit = limit });
    }

    public async Task<MenuItem?> GetItemByIdAsync(int id, int businessId) {
        using var conn = _factory.CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<MenuItem>(
            "SELECT * FROM MenuItems WHERE Id = @Id AND BusinessId = @BusinessId",
            new { Id = id, BusinessId = businessId });
    }

    public async Task<int> CreateItemAsync(MenuItem item) {
        using var conn = _factory.CreateConnection();
        var sql = @"INSERT INTO MenuItems (BusinessId, CategoryId, Name, Description, Price, ImageUrl, IsActive, SortOrder, CreatedAt, UpdatedAt)
                    OUTPUT INSERTED.Id
                    VALUES (@BusinessId, @CategoryId, @Name, @Description, @Price, @ImageUrl, @IsActive, @SortOrder, @CreatedAt, @UpdatedAt)";
        return await conn.QuerySingleAsync<int>(sql, item);
    }

    public async Task UpdateItemAsync(MenuItem item) {
        using var conn = _factory.CreateConnection();
        var sql = @"UPDATE MenuItems SET CategoryId = @CategoryId, Name = @Name, Description = @Description, Price = @Price, 
                    ImageUrl = @ImageUrl, IsActive = @IsActive, SortOrder = @SortOrder, UpdatedAt = @UpdatedAt
                    WHERE Id = @Id AND BusinessId = @BusinessId";
        await conn.ExecuteAsync(sql, item);
    }

    public async Task DeleteItemAsync(int id, int businessId) {
        using var conn = _factory.CreateConnection();
        await conn.ExecuteAsync("DELETE FROM MenuItems WHERE Id = @Id AND BusinessId = @BusinessId", new { Id = id, BusinessId = businessId });
    }
    
    public async Task DeleteItemsByCategoryIdAsync(int categoryId, int businessId) {
        using var conn = _factory.CreateConnection();
        await conn.ExecuteAsync("DELETE FROM MenuItems WHERE CategoryId = @CategoryId AND BusinessId = @BusinessId", new { CategoryId = categoryId, BusinessId = businessId });
    }

    public async Task<int> GetItemCountByCategoryIdAsync(int categoryId, int businessId) {
        using var conn = _factory.CreateConnection();
        return await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM MenuItems WHERE CategoryId = @CategoryId AND BusinessId = @BusinessId",
            new { CategoryId = categoryId, BusinessId = businessId });
    }

    public async Task<int> CreateSourceAsync(MenuSource source) {
        using var conn = _factory.CreateConnection();
        var sql = @"INSERT INTO MenuSources (BusinessId, Type, SourceUrl, FilePath, OriginalFileName, Status, CreatedAt)
                    OUTPUT INSERTED.Id
                    VALUES (@BusinessId, @Type, @SourceUrl, @FilePath, @OriginalFileName, @Status, @CreatedAt)";
        return await conn.QuerySingleAsync<int>(sql, source);
    }



    public async Task<IEnumerable<MenuSource>> GetSourcesByBusinessIdAsync(int businessId) {
        using var conn = _factory.CreateConnection();
        var sql = "SELECT * FROM MenuSources WHERE BusinessId = @BusinessId ORDER BY CreatedAt DESC";
        return await conn.QueryAsync<MenuSource>(sql, new { BusinessId = businessId });
    }

    public async Task<MenuSource?> GetSourceByIdAsync(int id, int businessId) {
        using var conn = _factory.CreateConnection();
        var sql = "SELECT * FROM MenuSources WHERE Id = @Id AND BusinessId = @BusinessId";
        return await conn.QuerySingleOrDefaultAsync<MenuSource>(sql, new { Id = id, BusinessId = businessId });
    }

    public async Task UpdateSourceAsync(MenuSource source) {
        using var conn = _factory.CreateConnection();
        var sql = @"UPDATE MenuSources SET 
                        Status = @Status 
                    WHERE Id = @Id AND BusinessId = @BusinessId";
        await conn.ExecuteAsync(sql, source);
    }

    public async Task DeleteSourceAsync(int id, int businessId) {
        using var conn = _factory.CreateConnection();
        var sql = "DELETE FROM MenuSources WHERE Id = @Id AND BusinessId = @BusinessId";
        await conn.ExecuteAsync(sql, new { Id = id, BusinessId = businessId });
    }


}

public class CampaignRepository : ICampaignRepository {
    private readonly IDbConnectionFactory _factory;

    public CampaignRepository(IDbConnectionFactory factory) {
        _factory = factory;
    }

    public async Task<Campaign?> GetByIdAsync(int id) {
        using var conn = _factory.CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<Campaign>("SELECT * FROM Campaigns WHERE Id = @Id", new { Id = id });
    }

    public async Task<IEnumerable<Campaign>> GetByBusinessIdAsync(int businessId) {
        using var conn = _factory.CreateConnection();
        return await conn.QueryAsync<Campaign>("SELECT * FROM Campaigns WHERE BusinessId = @BusinessId ORDER BY CreatedAt DESC", new { BusinessId = businessId });
    }

    public async Task<IEnumerable<Campaign>> GetActiveCampaignsAsync() {
        using var conn = _factory.CreateConnection();
        var sql = @"SELECT c.* FROM Campaigns c
                    JOIN Businesses b ON b.Id = c.BusinessId
                    WHERE " + CampaignVisibilitySql.Predicate + " ORDER BY c.CreatedAt DESC";
        return await conn.QueryAsync<Campaign>(sql, new { Today = TurkeyClock.Today() });
    }

    public async Task<int> AddAsync(Campaign campaign) {
        using var conn = _factory.CreateConnection();
        var sql = @"
            INSERT INTO Campaigns (
                BusinessId, Title, Description, Conditions, OriginalLang, FixedPrice, 
                StartDate, EndDate, StartTime, EndTime, Status, IsFeatured, 
                FeaturedUntil, CreatedAt, UpdatedAt, CampaignType, BadgeText, 
                ImageUrl, ViewCount, UsageCount, DiscountRate, IsActive
            ) VALUES (
                @BusinessId, @Title, @Description, @Conditions, @OriginalLang, @FixedPrice, 
                @StartDate, @EndDate, @StartTime, @EndTime, @Status, @IsFeatured, 
                @FeaturedUntil, @CreatedAt, @UpdatedAt, @CampaignType, @BadgeText, 
                @ImageUrl, @ViewCount, @UsageCount, @DiscountRate, @IsActive
            );
            SELECT CAST(SCOPE_IDENTITY() as int);";
        return await conn.QuerySingleAsync<int>(sql, campaign);
    }

    public async Task UpdateAsync(Campaign campaign) {
        using var conn = _factory.CreateConnection();
        var sql = @"
            UPDATE Campaigns SET 
                Title = @Title,
                Description = @Description,
                Conditions = @Conditions,
                FixedPrice = @FixedPrice,
                StartDate = @StartDate,
                EndDate = @EndDate,
                StartTime = @StartTime,
                EndTime = @EndTime,
                Status = @Status,
                IsFeatured = @IsFeatured,
                FeaturedUntil = @FeaturedUntil,
                UpdatedAt = @UpdatedAt,
                CampaignType = @CampaignType,
                BadgeText = @BadgeText,
                ImageUrl = @ImageUrl,
                ViewCount = @ViewCount,
                UsageCount = @UsageCount,
                DiscountRate = @DiscountRate,
                IsActive = @IsActive
            WHERE Id = @Id AND BusinessId = @BusinessId";
        await conn.ExecuteAsync(sql, campaign);
    }

    public async Task<bool> DeleteAsync(int id, int businessId) {
        using var conn = _factory.CreateConnection();
        conn.Open();
        using var transaction = conn.BeginTransaction();
        var target = await conn.QuerySingleOrDefaultAsync<int?>(
            "SELECT Id FROM Campaigns WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id AND BusinessId = @BusinessId",
            new { Id = id, BusinessId = businessId }, transaction);
        if (target is null) return false;

        await conn.ExecuteAsync("DELETE FROM Favorites WHERE CampaignId = @Id", new { Id = id }, transaction);
        await conn.ExecuteAsync("UPDATE Notifications SET CampaignId = NULL WHERE CampaignId = @Id", new { Id = id }, transaction);
        var deleted = await conn.ExecuteAsync(
            "DELETE FROM Campaigns WHERE Id = @Id AND BusinessId = @BusinessId",
            new { Id = id, BusinessId = businessId }, transaction);
        if (deleted != 1) return false;
        transaction.Commit();
        return true;
    }
}

public class UserBusinessVisitRepository : IUserBusinessVisitRepository {
    private readonly IDbConnectionFactory _factory;
    public UserBusinessVisitRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task RecordVisitAsync(int userId, int businessId) {
        using var conn = _factory.CreateConnection();
        // Check if a visit was recorded recently (e.g., within 24 hours) to prevent double counting
        var recentCount = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM UserBusinessVisits WHERE UserId = @UserId AND BusinessId = @BusinessId AND VisitedAt > DATEADD(hour, -24, GETUTCDATE())",
            new { UserId = userId, BusinessId = businessId });
            
        if (recentCount == 0) {
            await conn.ExecuteAsync(
                "INSERT INTO UserBusinessVisits (UserId, BusinessId, VisitedAt, CreatedAt) VALUES (@UserId, @BusinessId, GETUTCDATE(), GETUTCDATE())",
                new { UserId = userId, BusinessId = businessId });
        }
    }

    public async Task<IEnumerable<UserBusinessVisit>> GetRecentVisitsAsync(int userId, int limit = 10) {
        using var conn = _factory.CreateConnection();
        return await conn.QueryAsync<UserBusinessVisit>(
            "SELECT TOP (@Limit) * FROM UserBusinessVisits WHERE UserId = @UserId ORDER BY VisitedAt DESC",
            new { UserId = userId, Limit = limit });
    }

    public async Task<IEnumerable<dynamic>> GetFrequentVisitsAsync(int userId, int limit = 10) {
        using var conn = _factory.CreateConnection();
        return await conn.QueryAsync(
            @"SELECT TOP (@Limit) v.BusinessId, b.CategoryId, COUNT(*) as VisitCount, MAX(v.VisitedAt) as LastVisit
              FROM UserBusinessVisits v
              INNER JOIN Businesses b ON b.Id = v.BusinessId
              WHERE v.UserId = @UserId AND b.IsActive = 1 AND b.IsApproved = 1
              GROUP BY v.BusinessId, b.CategoryId
              ORDER BY VisitCount DESC, LastVisit DESC",
            new { UserId = userId, Limit = limit });
    }
}
