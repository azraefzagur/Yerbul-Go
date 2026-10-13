using Yerbul.Domain.Entities;

namespace Yerbul.Domain.Interfaces;

public interface IAdminBusinessRepository {
    Task<IEnumerable<AdminBusinessApplication>> GetApplicationsAsync(string status);
    Task<AdminBusinessApplication?> GetApplicationAsync(int businessId);
    Task<AdminBusinessCounts> GetCountsAsync();
    Task<IEnumerable<AdminBusinessDecision>> GetDecisionsAsync(int businessId);
    Task<bool> DecideAsync(int businessId, int adminUserId, string decision, string? reason);
}
