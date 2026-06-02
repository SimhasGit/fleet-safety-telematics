namespace FleetSafety.Core.Models;

public class Vehicle
{
    // String PK — we use the vehicle's actual registration/device ID.
    public string VehicleId          { get; set; } = string.Empty;
    public string RegistrationNumber { get; set; } = string.Empty;
    public string Make               { get; set; } = string.Empty;
    public string Model              { get; set; } = string.Empty;

    // Navigation: one Vehicle → many DrivingEvents
    public ICollection<DrivingEvent> Events { get; set; } = new List<DrivingEvent>();
}
