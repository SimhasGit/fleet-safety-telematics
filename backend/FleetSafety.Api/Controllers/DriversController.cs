using FleetSafety.Api.Data;
using FleetSafety.Core.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetSafety.Api.Controllers;

[ApiController]
[Route("api/drivers")]
public class DriversController : ControllerBase
{
    private readonly FleetDbContext _db;
    public DriversController(FleetDbContext db) => _db = db;

    /// <summary>GET /api/drivers — list all known drivers.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<Driver>), 200)]
    public async Task<IActionResult> GetDrivers()
    {
        var drivers = await _db.Drivers.ToListAsync();
        return Ok(drivers);
    }
}
