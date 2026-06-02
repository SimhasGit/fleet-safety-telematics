namespace FleetSafety.Core.Models;

public class Driver
{
    public string DriverId { get; set; } = string.Empty;
    public string Name     { get; set; } = string.Empty;

    // Navigation: one Driver → many DrivingEvents
    public ICollection<DrivingEvent> Events { get; set; } = new List<DrivingEvent>();
}
