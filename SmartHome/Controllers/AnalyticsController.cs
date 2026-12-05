using Microsoft.AspNetCore.Mvc;
using SmartHome.Models;
using SmartHome.Services;

namespace SmartHome.Controllers;

[ApiController]
[Route("api/analytics")]
public class AnalyticsController : ControllerBase
{
    private readonly AnalyticsService _service;

    public AnalyticsController(AnalyticsService service)
    {
        _service = service;
    }

    // GET /api/analytics/energy-ranking?day=2026-10-24
    [HttpGet("energy-ranking")]
    public IActionResult EnergyRanking([FromQuery] string? day) => Ok(Array.Empty<object>());

    // GET /api/analytics/energy-comparison
    [HttpGet("energy-comparison")]
    public IActionResult EnergyComparison() => Ok(Array.Empty<object>());

    // GET /api/analytics/overview (iz plana, frontend ga za sada ne poziva)
    [HttpGet("overview")]
    public IActionResult Overview() => Ok(new { });

    [HttpPost("measurements/{deviceId}")]
    public async Task<IActionResult> AddMeasurement(
        string deviceId, [FromBody] AddMeasurementRequest dto
        )
    {
        try
        {
            await _service.AddMeasurement(deviceId, dto);
            return Ok();
        }
        catch(Exception e)
        {
            return BadRequest(e.Message);
        }
    }

    [HttpGet("measurements/{deviceId}")]
    public async Task<IActionResult> GetMeasurement(
        string deviceId, MeasurementType type, DateTime from, DateTime to
        )
    {
        try
        {
            var result = await _service.GetAsync(deviceId, type, from, to);
            return Ok(result);
        }
        catch(Exception e)
        {
            return BadRequest(e.Message);
        }
    }
}