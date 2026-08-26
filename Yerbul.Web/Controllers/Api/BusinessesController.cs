using Microsoft.AspNetCore.Mvc;
using Yerbul.Domain.Interfaces;

namespace Yerbul.Web.Controllers.Api;

[ApiController]
[Route("api/[controller]")]
public class BusinessesController : ControllerBase {
    
    private readonly IBusinessRepository _businessRepository;

    public BusinessesController(IBusinessRepository businessRepository) {
        _businessRepository = businessRepository;
    }

    [HttpGet]
    public async Task<IActionResult> GetActiveBusinesses([FromQuery] int? cityId, [FromQuery] int? districtId, [FromQuery] int? categoryId, [FromQuery] string? search) {
        var businesses = await _businessRepository.GetAllActiveAsync(cityId, districtId, categoryId, search);
        return Ok(businesses);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetBusiness(int id) {
        var business = await _businessRepository.GetByIdAsync(id);
        if (business == null) return NotFound();
        return Ok(business);
    }
}
