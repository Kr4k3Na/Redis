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

    [HttpPost("post")]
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
    
    [HttpGet("get/{id}")]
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

    [HttpGet("get")]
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

    [HttpDelete("delete/{id}")]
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
}