using Microsoft.AspNetCore.Mvc;
using WeatherHistoryDemo.Server.Services;

namespace WeatherHistoryDemo.Server.Controllers;

[ApiController]
[Route("api/weather")]
public sealed class WeatherController(IWeatherService weatherService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var entries = await weatherService.GetWeatherAsync(cancellationToken);
        return Ok(entries);
    }
}
