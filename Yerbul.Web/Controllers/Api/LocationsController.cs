using Microsoft.AspNetCore.Mvc;
using Yerbul.Domain.Interfaces;

namespace Yerbul.Web.Controllers.Api;

[ApiController]
[Route("api/[controller]")]
public class LocationsController : ControllerBase {
    
    private readonly ILocationRepository _locationRepository;

    public LocationsController(ILocationRepository locationRepository) {
        _locationRepository = locationRepository;
    }

    [HttpGet("cities")]
    public async Task<IActionResult> GetCities() {
        var cities = await _locationRepository.GetCitiesAsync();
        return Ok(cities);
    }

    [HttpGet("cities/{cityId}/districts")]
    public async Task<IActionResult> GetDistricts(int cityId) {
        var districts = await _locationRepository.GetDistrictsByCityAsync(cityId);
        return Ok(districts);
    }

    [HttpGet("cities/{cityId}/tax-offices")]
    public async Task<IActionResult> GetTaxOffices(int cityId) {
        var offices = await _locationRepository.GetTaxOfficesByCityAsync(cityId);
        return Ok(offices);
    }

    [HttpGet("districts/{districtId}/neighborhoods")]
    public async Task<IActionResult> GetNeighborhoods(int districtId) {
        var neighborhoods = await _locationRepository.GetNeighborhoodsByDistrictAsync(districtId);
        return Ok(neighborhoods);
    }
}
