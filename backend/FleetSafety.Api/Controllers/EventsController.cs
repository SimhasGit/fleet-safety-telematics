using FleetSafety.Api.Data;
using FleetSafety.Api.Models;
using FleetSafety.Core.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetSafety.Api.Controllers;

[ApiController]
[Route("api/events")]
public class EventsController : ControllerBase
{
    private readonly FleetDbContext _db;

    public EventsController(FleetDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// GET /api/events
    /// Optional query parameters: vehicleId, driverId, eventType, from, to
    /// Example: /api/events?vehicleId=V001&amp;from=2024-06-01&amp;to=2024-06-30
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<DrivingEventDto>), 200)]
    public async Task<IActionResult> GetEvents(
        [FromQuery] string?   vehicleId  = null,
        [FromQuery] string?   driverId   = null,
        [FromQuery] string?   eventType  = null,
        [FromQuery] DateTime? from       = null,
        [FromQuery] DateTime? to         = null,
        [FromQuery] int       page       = 1,
        [FromQuery] int       pageSize   = 50)
    {
        // Build query dynamically — EF Core translates this to SQL WHERE clauses.
        // 'AsQueryable()' starts a lazy query that doesn't hit the DB until ToListAsync().
        var query = _db.DrivingEvents.AsQueryable();

        if (!string.IsNullOrEmpty(vehicleId))
            query = query.Where(e => e.VehicleId == vehicleId);

        if (!string.IsNullOrEmpty(driverId))
            query = query.Where(e => e.DriverId == driverId);

        if (!string.IsNullOrEmpty(eventType) && Enum.TryParse<EventType>(eventType, out var parsedType))
            query = query.Where(e => e.EventType == parsedType);

        if (from.HasValue)
            query = query.Where(e => e.Timestamp >= from.Value);

        if (to.HasValue)
            query = query.Where(e => e.Timestamp <= to.Value);

        // Sort newest first, paginate, then project to DTO in memory so
        // enum .ToString() runs in C# rather than being translated to SQL.
        var rows = await query
            .OrderByDescending(e => e.Timestamp)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var events = rows.Select(e => new DrivingEventDto(
            e.Id,
            e.VehicleId,
            e.DriverId,
            e.EventType.ToString(),
            e.Timestamp,
            e.SpeedKmh,
            e.Latitude,
            e.Longitude,
            e.Severity.ToString(),
            e.Details
        )).ToList();

        return Ok(events);
    }
}
