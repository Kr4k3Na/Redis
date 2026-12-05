using Microsoft.AspNetCore.Mvc;
using SmartHome.Models;
using SmartHome.Services;

namespace SmartHome.Controllers;

[ApiController]
[Route("api/devices")]
public class DevicesController : ControllerBase
{
    private readonly DeviceService _service;

    public DevicesController(DeviceService service)
    {
        _service = service;
    }

    [HttpPost]
    public async Task<IActionResult> Post([FromBody] CreateDeviceRequest dto)
    {
        try
        {
            var result = await _service.CreateAsync(dto);
            return Ok(result);
        }
        catch(Exception e)
        {
            return BadRequest(e.Message);
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int skip = 0, int take = 25)
    {
        try
        {
            var result = await _service.ReadAllAsync(skip, take);
            return Ok(result);
        }
        catch(Exception e)
        {
            return BadRequest(e.Message);
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(string id)
    {
        try
        {
            var result = await _service.ReadAsync(id);
            return Ok(result);
        }
        catch(Exception e)
        {
            return BadRequest(e.Message);
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateDeviceRequest dto)
    {
        try
        {
            var result = await _service.UpdateAsync(id, dto);
            return Ok(result);
        }
        catch(Exception e)
        {
            return BadRequest(e.Message);
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        try
        {
            var result = await _service.DeleteAsync(id);
            return Ok(result);
        }
        catch(Exception e)
        {
            return BadRequest(e.Message);
        }
    }

    [HttpGet("types/{type}")]
    public async Task<IActionResult> Get(DeviceType type)
    {
        try
        {
            var result = await _service.ReadTypeAllAsync(type);
            return Ok(result);
        }
        catch(Exception e)
        {
            return BadRequest(e.Message);
        }
    }

    [HttpGet("statuses/{status}")]
    public async Task<IActionResult> Get(DeviceStatus status)
    {
        try
        {
            var result = await _service.ReadStatusAllAsync(status);
            return Ok(result);
        }
        catch(Exception e)
        {
            return BadRequest(e.Message);
        }
    }

    [HttpGet("filter/{type}/{status}")]
    public async Task<IActionResult> Get(DeviceType type, DeviceStatus status)
    {
        try
        {
            var result = await _service.ReadFilterAllAsync(type, status);
            return Ok(result);
        }
        catch(Exception e)
        {
            return BadRequest(e.Message);
        }
    }

    [HttpGet("config/{id}")]
    public async Task<IActionResult> GetConfigAsync(string id)
    {
        try
        {
            var result = await _service.ReadConfigAsync(id);
            return Ok(result);
        }
        catch(Exception e)
        {
            return BadRequest(e.Message);
        }
    }
}