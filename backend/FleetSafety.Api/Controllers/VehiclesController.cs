using FleetSafety.Api.Data;
using FleetSafety.Core.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetSafety.Api.Controllers;

[ApiController]
[Route("api/vehicles")]
public class VehiclesController : ControllerBase
{
    private readonly FleetDbContext _db;
    public VehiclesController(FleetDbContext db) => _db = db;

    /// <summary>GET /api/vehicles — list all known vehicles.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<Vehicle>), 200)]
    public async Task<IActionResult> GetVehicles()
    {
        var vehicles = await _db.Vehicles.ToListAsync();
        return Ok(vehicles);
    }
}
