using Microsoft.AspNetCore.Mvc;

namespace StoreManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            status = "ok",
            service = "StoreManagement",
            version = "v1"
        });
    }
}
