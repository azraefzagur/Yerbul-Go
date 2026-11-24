using Microsoft.AspNetCore.Mvc;
using Yerbul.Web.Services;

namespace Yerbul.Web.Controllers.Api;

[ApiController]
[Route("api/yeri/status")]
public sealed class YeriStatusController(YeriModelStatus status, IConfiguration configuration) : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(configuration["AI:Provider"]?.Equals("Ollama", StringComparison.OrdinalIgnoreCase) == true
        ? new { status = status.State, errorCode = status.ErrorCode }
        : new { status = "ready", errorCode = (string?)null });
}
