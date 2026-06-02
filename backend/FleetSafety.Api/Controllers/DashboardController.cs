using FleetSafety.Api.Data;
using FleetSafety.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetSafety.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
public class DashboardController : ControllerBase
{
    private readonly FleetDbContext _db;
    public DashboardController(FleetDbContext db) => _db = db;

    /// <summary>
    /// GET /api/dashboard/summary
    /// Returns aggregate stats for the dashboard cards and chart.
    /// All queries run in a single round-trip using EF Core async methods.
    /// </summary>
    [HttpGet("summary")]
    [ProducesResponseType(typeof(DashboardSummaryDto), 200)]
    public async Task<IActionResult> GetSummary()
    {
        // Run all three queries concurrently using Task.WhenAll —
        // like Promise.all() in JavaScript or asyncio.gather() in Python.
        var totalEventsTask = _db.DrivingEvents.CountAsync();

        // Group by EventType and count — project to string in memory after ToList
        var countByTypeTask = _db.DrivingEvents
            .GroupBy(e => e.EventType)
            .Select(g => new { Type = g.Key, Count = g.Count() })
            .ToListAsync();

        // Top 5 drivers by event count, joined with Drivers table for name
        var topDriversTask = _db.DrivingEvents
            .GroupBy(e => e.DriverId)
            .Select(g => new { DriverId = g.Key, EventCount = g.Count() })
            .OrderByDescending(g => g.EventCount)
            .Take(5)
            .Join(_db.Drivers,
                  g => g.DriverId,
                  d => d.DriverId,
                  (g, d) => new RiskyDriverDto(g.DriverId, d.Name, g.EventCount))
            .ToListAsync();

        // Events grouped by calendar date — format to string in memory after ToList
        var overTimeTask = _db.DrivingEvents
            .GroupBy(e => e.Timestamp.Date)
            .Select(g => new { Date = g.Key, Count = g.Count() })
            .OrderBy(g => g.Date)
            .ToListAsync();

        // Await all at once
        await Task.WhenAll(totalEventsTask, countByTypeTask, topDriversTask, overTimeTask);

        var countByType = (await countByTypeTask)
            .ToDictionary(x => x.Type.ToString(), x => x.Count);

        var overTime = (await overTimeTask)
            .Select(x => new EventsOverTimeDto(x.Date.ToString("yyyy-MM-dd"), x.Count))
            .ToList();

        return Ok(new DashboardSummaryDto(
            TotalEvents     : await totalEventsTask,
            CountByType     : countByType,
            TopRiskyDrivers : await topDriversTask,
            EventsOverTime  : overTime
        ));
    }
}
