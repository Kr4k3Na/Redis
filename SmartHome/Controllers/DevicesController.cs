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
    public IActionResult Post([FromBody] CreateDeviceRequest dto)
    {
        try
        {
            var result = _service.Create(dto);
            return Ok(result);
        }
        catch(Exception e)
        {
            return BadRequest(e.Message);
        }
    }

    [HttpGet]
    public IActionResult GetAll([FromQuery] int skip = 0, int take = 25)
    {
        try
        {
            var result = _service.ReadAll(skip, take);
            return Ok(result);
        }
        catch(Exception e)
        {
            return BadRequest(e.Message);
        }
    }

    [HttpGet("{id}")]
    public IActionResult Get(string id)
    {
        try
        {
            var result = _service.Read(id);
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
            var result = await _service.Update(id, dto);
            return Ok(result);
        }
        catch(Exception e)
        {
            return BadRequest(e.Message);
        }
    }

    [HttpDelete("{id}")]
    public IActionResult Delete(string id)
    {
        try
        {
            var result = _service.Delete(id);
            return Ok(result);
        }
        catch(Exception e)
        {
            return BadRequest(e.Message);
        }
    }

    [HttpGet("types/{type}")]
    public IActionResult Get(DeviceType type)
    {
        try
        {
            var result = _service.ReadTypeAll(type);
            return Ok(result);
        }
        catch(Exception e)
        {
            return BadRequest(e.Message);
        }
    }

    [HttpGet("statuses/{status}")]
    public IActionResult Get(DeviceStatus status)
    {
        try
        {
            var result = _service.ReadStatusAll(status);
            return Ok(result);
        }
        catch(Exception e)
        {
            return BadRequest(e.Message);
        }
    }

    [HttpGet("filter/{type}/{status}")]
    public IActionResult Get(DeviceType type, DeviceStatus status)
    {
        try
        {
            var result = _service.ReadFilterAll(type, status);
            return Ok(result);
        }
        catch(Exception e)
        {
            return BadRequest(e.Message);
        }
    }

    [HttpGet("config/{id}")]
    public IActionResult GetConfig(string id)
    {
        try
        {
            var result = _service.ReadConfig(id);
            return Ok(result);
        }
        catch(Exception e)
        {
            return BadRequest(e.Message);
        }
    }
}