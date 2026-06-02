namespace FleetSafety.Core.Models;

// ---------- Enums -----------------------------------------------------------

/// <summary>
/// The three categories of risky driving this engine detects.
/// Using an enum (instead of a string) ensures typo-safety and enables
/// switch expressions and pattern matching in C#.
/// </summary>
public enum EventType
{
    Speeding,
    HarshBraking,
    RapidAcceleration
}

/// <summary>
/// How serious the event is. Scored from the speed data.
/// </summary>
public enum Severity
{
    Low,
    Medium,
    High
}

// ---------- Entity ----------------------------------------------------------

/// <summary>
/// The OUTPUT of the rules engine — a detected risky driving event.
/// This is also the entity that gets stored in the database.
/// </summary>
public class DrivingEvent
{
    // 'int' primary key — EF Core will auto-increment this in SQL Server.
    public int       Id        { get; set; }
    public string    VehicleId { get; set; } = string.Empty;
    public string    DriverId  { get; set; } = string.Empty;
    public EventType EventType { get; set; }
    public DateTime  Timestamp { get; set; }
    public double    SpeedKmh  { get; set; }
    public double    Latitude  { get; set; }
    public double    Longitude { get; set; }
    public Severity  Severity  { get; set; }

    // Human-readable explanation, e.g. "Speed 130 km/h exceeded limit of 110"
    public string Details { get; set; } = string.Empty;

    // Navigation properties — EF Core uses these to join tables.
    // The '?' marks them as nullable (they aren't always loaded from DB).
    public Vehicle? Vehicle { get; set; }
    public Driver?  Driver  { get; set; }
}
