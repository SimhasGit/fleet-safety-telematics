// Namespace groups related files together — like a Java package.
namespace FleetSafety.Core.Models;

/// <summary>
/// A single raw data point sent by the vehicle's GPS/OBD unit.
/// This is the INPUT to the rules engine. It may or may not be persisted.
/// </summary>
public class TelematicsReading
{
    public DateTime Timestamp  { get; set; }
    public string   VehicleId  { get; set; } = string.Empty;
    public string   DriverId   { get; set; } = string.Empty;
    public double   SpeedKmh   { get; set; }
    public double   Latitude   { get; set; }
    public double   Longitude  { get; set; }
}
