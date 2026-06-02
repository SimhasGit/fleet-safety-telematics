// DTOs (Data Transfer Objects) — shapes of what the API sends/receives.
// Keeping DTOs separate from domain models is good practice:
// it lets you change the DB schema without breaking API consumers.
namespace FleetSafety.Api.Models;

// ---- Ingest ----------------------------------------------------------------

/// <summary>Single row in the CSV — plain class with setters so CsvHelper can map it.</summary>
public class TelematicsReadingDto
{
    public DateTime Timestamp { get; set; }
    public string   VehicleId { get; set; } = string.Empty;
    public string   DriverId  { get; set; } = string.Empty;
    public double   SpeedKmh  { get; set; }
    public double   Latitude  { get; set; }
    public double   Longitude { get; set; }
}

/// <summary>Response from /api/ingest.</summary>
public record IngestResultDto(
    int ReadingsProcessed,
    int EventsDetected,
    int NewVehicles,
    int NewDrivers
);

// ---- Events ----------------------------------------------------------------

/// <summary>A single event returned by GET /api/events.</summary>
public record DrivingEventDto(
    int      Id,
    string   VehicleId,
    string   DriverId,
    string   EventType,
    DateTime Timestamp,
    double   SpeedKmh,
    double   Latitude,
    double   Longitude,
    string   Severity,
    string   Details
);

// ---- Dashboard -------------------------------------------------------------

public record DashboardSummaryDto(
    int                    TotalEvents,
    Dictionary<string,int> CountByType,      // { "Speeding": 42, ... }
    List<RiskyDriverDto>   TopRiskyDrivers,  // top 5
    List<EventsOverTimeDto> EventsOverTime   // events grouped by day
);

public record RiskyDriverDto(string DriverId, string DriverName, int EventCount);

public record EventsOverTimeDto(string Date, int Count);
