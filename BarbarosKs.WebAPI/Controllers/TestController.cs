using System.Reflection;
using Microsoft.AspNetCore.Mvc;

namespace BarbarosKs.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TestController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            message = "API başarıyla çalışıyor!",
            timestamp = DateTime.Now,
            version = "1.0.0"
        });
    }

    [HttpGet("health")]
    public IActionResult Health()
    {
        return Ok(new
        {
            status = "Healthy",
            service = "Barbaros Korsan Simulator API",
            timestamp = DateTime.UtcNow
        });
    }

    [HttpGet("info")]
    public IActionResult Info()
    {
        return Ok(new
        {
            applicationName = "Barbaros Korsan Simulator",
            environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production",
            machineName = Environment.MachineName,
            version = Assembly.GetExecutingAssembly().GetName().Version?.ToString()
        });
    }
}