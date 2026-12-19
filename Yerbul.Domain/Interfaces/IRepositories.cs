namespace Yerbul.Domain.Interfaces;
using Yerbul.Domain.Entities;

public interface IUserRepository {
    Task<User?> GetByIdAsync(int id);
    Task<User?> GetByEmailAsync(string email);
    Task<int> AddAsync(User user);
    Task UpdateAsync(User user);
    Task<bool> UpdatePasswordHashAsync(int userId, string expectedHash, string newHash, Guid newSecurityStamp);
}

public interface IProfileRepository {
    Task<Profile?> GetByUserIdAsync(int userId);
    Task<int> AddAsync(Profile profile);
    Task UpdateAsync(Profile profile);
}

public interface IBusinessRepository {
    Task<Business?> GetByIdAsync(int id);
    Task<Business?> GetByOwnerIdAsync(int ownerUserId);
    Task<IEnumerable<Business>> GetAllActiveAsync(int? cityId, int? districtId, int? categoryId = null, string? search = null);
    Task<int> AddAsync(Business business);
    Task UpdateAsync(Business business);
    Task<bool> UpdateIfUnchangedAsync(Business business, Business original);
    Task<DateTime?> UpdateImageAsync(int id, string type, string path);
    Task DeleteAsync(int id);
}

public interface IBusinessFollowRepository {
    Task<(IEnumerable<FollowedBusinessSummary> Items, int Total)> SearchAsync(string query, int page, int pageSize);
    Task<IEnumerable<FollowedBusinessSummary>> GetFollowingAsync(int userId);
    Task<int> GetFollowerCountAsync(int businessId);
    Task<bool> IsFollowingAsync(int userId, int businessId);
    Task<bool> FollowAsync(int userId, int businessId);
    Task UnfollowAsync(int userId, int businessId);
}

public interface ICampaignRepository {
    Task<Campaign?> GetByIdAsync(int id);
    Task<IEnumerable<Campaign>> GetByBusinessIdAsync(int businessId);
    Task<IEnumerable<Campaign>> GetActiveCampaignsAsync();
    Task<int> AddAsync(Campaign campaign);
    Task UpdateAsync(Campaign campaign);
    Task<bool> DeleteAsync(int id, int businessId);
}

public interface ICategoryRepository {
    Task<IEnumerable<Category>> GetAllAsync();
    Task<Category?> GetBySlugAsync(string slug);
}

public interface ILocationRepository {
    Task<IEnumerable<City>> GetCitiesAsync();
    Task<IEnumerable<District>> GetDistrictsByCityAsync(int cityId);
    Task<IEnumerable<Neighborhood>> GetNeighborhoodsByDistrictAsync(int districtId);
    Task<IEnumerable<TaxOffice>> GetTaxOfficesByCityAsync(int cityId);
}

public interface IReviewRepository {
    Task<IEnumerable<Review>> GetByBusinessIdAsync(int businessId);
    Task<int> AddAsync(Review review);
    Task UpdateStatusAsync(int id, bool isApproved);
}

public interface ITranslationQueueRepository {
    Task<IEnumerable<TranslationQueue>> GetPendingAsync(int limit);
    Task AddAsync(TranslationQueue queue);
    Task UpdateStatusAsync(int id, string status, string? errorMessage = null);
}

public interface IContentTranslationRepository {
    Task<ContentTranslation?> GetTranslationAsync(string entityType, int entityId, string fieldName, string langCode);
    Task UpsertAsync(ContentTranslation translation);
}

public interface IAIScoreRepository {
    Task<BusinessAIScore?> GetByBusinessIdAsync(int businessId);
    Task UpsertAsync(BusinessAIScore score);
}

// Daha fazla repository ihtiyaca göre eklenecektir.

public interface IUserBusinessVisitRepository {
    Task RecordVisitAsync(int userId, int businessId);
    Task<IEnumerable<UserBusinessVisit>> GetRecentVisitsAsync(int userId, int limit = 10);
    Task<IEnumerable<dynamic>> GetFrequentVisitsAsync(int userId, int limit = 10);
}
