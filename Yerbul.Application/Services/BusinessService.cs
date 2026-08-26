using Yerbul.Domain.Entities;
using Yerbul.Domain.Interfaces;

namespace Yerbul.Application.Services;

public class BusinessService {
    private readonly IBusinessRepository _businessRepository;

    public BusinessService(IBusinessRepository businessRepository) {
        _businessRepository = businessRepository;
    }

    public async Task<IEnumerable<Business>> GetActiveBusinessesAsync(int? cityId, int? districtId) {
        // Business logic, cache kontrolü, loglama yapılabilir
        return await _businessRepository.GetAllActiveAsync(cityId, districtId);
    }
}
