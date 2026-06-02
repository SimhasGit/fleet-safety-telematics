// [ApiController] + [Route] attributes wire HTTP paths to this class.
using CsvHelper;
using CsvHelper.Configuration;
using FleetSafety.Api.Data;
using FleetSafety.Api.Models;
using FleetSafety.Core.Models;
using FleetSafety.Core.Services;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;

namespace FleetSafety.Api.Controllers;

[ApiController]
[Route("api/ingest")]
public class IngestController : ControllerBase
{
    private readonly FleetDbContext        _db;
    private readonly EventProcessorService _processor;

    // ASP.NET Core's DI container (like Spring IoC) injects these automatically.
    public IngestController(FleetDbContext db, EventProcessorService processor)
    {
        _db        = db;
        _processor = processor;
    }

    /// <summary>
    /// POST /api/ingest
    /// Accepts a CSV file upload. Runs the rules engine. Persists events.
    /// Returns a summary of what was detected.
    /// </summary>
    [HttpPost]
    [Consumes("multipart/form-data")]  // tells Swagger this endpoint expects a file upload
    [ProducesResponseType(typeof(IngestResultDto), 200)]
    public async Task<IActionResult> Ingest(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest("No file uploaded.");

        // ---- 1. Parse CSV --------------------------------------------------
        List<TelematicsReadingDto> dtos;
        try
        {
            using var reader = new StreamReader(file.OpenReadStream());
            // CsvHelper maps CSV columns to DTO properties by name (case-insensitive)
            var csvConfig = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HeaderValidated   = null,  // don't throw on missing columns
                MissingFieldFound = null   // don't throw on missing fields
            };
            using var csv = new CsvReader(reader, csvConfig);
            // Register a custom map so column names match the CSV header exactly
            csv.Context.RegisterClassMap<TelematicsReadingDtoMap>();
            dtos = csv.GetRecords<TelematicsReadingDto>().ToList();
        }
        catch (Exception ex)
        {
            return BadRequest($"CSV parse error: {ex.Message}");
        }

        // ---- 2. Map DTOs → domain objects ----------------------------------
        var readings = dtos.Select(d => new TelematicsReading
        {
            Timestamp = d.Timestamp,
            VehicleId = d.VehicleId,
            DriverId  = d.DriverId,
            SpeedKmh  = d.SpeedKmh,
            Latitude  = d.Latitude,
            Longitude = d.Longitude,
        }).ToList();

        // ---- 3. Upsert vehicles and drivers --------------------------------
        // 'Upsert' = insert if not exists. We don't want duplicate FK errors.
        var newVehicles = 0;
        var newDrivers  = 0;

        foreach (var vehicleId in readings.Select(r => r.VehicleId).Distinct())
        {
            if (!_db.Vehicles.Any(v => v.VehicleId == vehicleId))
            {
                _db.Vehicles.Add(new Vehicle { VehicleId = vehicleId, RegistrationNumber = vehicleId });
                newVehicles++;
            }
        }

        foreach (var driverId in readings.Select(r => r.DriverId).Distinct())
        {
            if (!_db.Drivers.Any(d => d.DriverId == driverId))
            {
                _db.Drivers.Add(new Driver { DriverId = driverId, Name = driverId });
                newDrivers++;
            }
        }

        await _db.SaveChangesAsync();

        // ---- 4. Run the rules engine ---------------------------------------
        var detectedEvents = _processor.Process(readings);

        // ---- 5. Persist detected events ------------------------------------
        // Map the domain events to EF entities
        var entities = detectedEvents.Select(e => new DrivingEvent
        {
            VehicleId = e.VehicleId,
            DriverId  = e.DriverId,
            EventType = e.EventType,
            Timestamp = e.Timestamp,
            SpeedKmh  = e.SpeedKmh,
            Latitude  = e.Latitude,
            Longitude = e.Longitude,
            Severity  = e.Severity,
            Details   = e.Details,
        }).ToList();

        _db.DrivingEvents.AddRange(entities);
        await _db.SaveChangesAsync();

        return Ok(new IngestResultDto(
            ReadingsProcessed: readings.Count,
            EventsDetected   : detectedEvents.Count,
            NewVehicles      : newVehicles,
            NewDrivers       : newDrivers
        ));
    }
}

// CsvHelper class map — tells CsvHelper how to read our CSV columns
public class TelematicsReadingDtoMap : ClassMap<TelematicsReadingDto>
{
    public TelematicsReadingDtoMap()
    {
        Map(m => m.Timestamp).Name("timestamp");
        Map(m => m.VehicleId).Name("vehicle_id");
        Map(m => m.DriverId).Name("driver_id");
        Map(m => m.SpeedKmh).Name("speed_kmh");
        Map(m => m.Latitude).Name("latitude");
        Map(m => m.Longitude).Name("longitude");
    }
}

