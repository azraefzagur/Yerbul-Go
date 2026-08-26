using Microsoft.AspNetCore.Mvc;
using Yerbul.Application.Services;

namespace Yerbul.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BusinessController : ControllerBase {
    private readonly BusinessService _businessService;

    public BusinessController(BusinessService businessService) {
        _businessService = businessService;
    }

    [HttpGet]
    public async Task<IActionResult> GetActiveBusinesses([FromQuery] int? cityId, [FromQuery] int? districtId) {
        var businesses = await _businessService.GetActiveBusinessesAsync(cityId, districtId);
        return Ok(businesses);
    }
}
