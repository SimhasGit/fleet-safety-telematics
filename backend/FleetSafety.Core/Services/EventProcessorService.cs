// 'using' imports namespaces — like Java's import or Python's from x import y.
using FleetSafety.Core.Models;

namespace FleetSafety.Core.Services;

/// <summary>
/// The heart of the project.
///
/// Pure, dependency-free service: takes raw telematics readings,
/// applies safety rules, and returns detected driving events.
/// No database, no HTTP, no logging — this makes it trivially testable.
///
/// Interview talking point: "I kept the rules engine pure so every code path
/// is covered by a unit test without any mocking."
/// </summary>
public class EventProcessorService
{
    private readonly RulesConfig _config;

    // Constructor injection — callers pass in the config (or a test config).
    // The 'readonly' keyword means _config can only be assigned here.
    public EventProcessorService(RulesConfig? config = null)
    {
        _config = config ?? new RulesConfig(); // use defaults if nothing passed
    }

    /// <summary>
    /// Process a batch of telematics readings and return all detected events.
    /// Readings can be in any order — the method sorts them internally.
    /// </summary>
    public IReadOnlyList<DrivingEvent> Process(IEnumerable<TelematicsReading> readings)
    {
        var events = new List<DrivingEvent>();

        // Group readings by vehicle so each vehicle's history is independent.
        // LINQ GroupBy is like SQL GROUP BY — key is VehicleId.
        var byVehicle = readings
            .GroupBy(r => r.VehicleId)
            .ToDictionary(g => g.Key, g => g.OrderBy(r => r.Timestamp).ToList());

        foreach (var (vehicleId, vehicleReadings) in byVehicle)
        {
            // Check each reading for speeding.
            foreach (var reading in vehicleReadings)
            {
                var speedingEvent = CheckSpeeding(reading);
                if (speedingEvent != null)
                    events.Add(speedingEvent);
            }

            // Check consecutive pairs for braking and acceleration.
            // 'Zip' pairs element[i] with element[i+1] — no manual index needed.
            foreach (var (prev, curr) in vehicleReadings.Zip(vehicleReadings.Skip(1)))
            {
                var gapSeconds = (curr.Timestamp - prev.Timestamp).TotalSeconds;

                // Skip pairs that are too far apart in time (data gap, not real motion).
                if (gapSeconds > _config.MaxGapSeconds || gapSeconds <= 0)
                    continue;

                var brakingEvent = CheckHarshBraking(prev, curr);
                if (brakingEvent != null)
                    events.Add(brakingEvent);

                var accelEvent = CheckRapidAcceleration(prev, curr);
                if (accelEvent != null)
                    events.Add(accelEvent);
            }
        }

        // Return sorted by time for a predictable result.
        return events.OrderBy(e => e.Timestamp).ToList().AsReadOnly();
    }

    // -------------------------------------------------------------------------
    // Private rule methods — each rule lives in its own method.
    // Returning null means "no event detected" (idiomatic C#).
    // -------------------------------------------------------------------------

    private DrivingEvent? CheckSpeeding(TelematicsReading r)
    {
        if (r.SpeedKmh <= _config.SpeedLimitKmh)
            return null; // no event — explicitly below or at the limit

        // Determine severity by how far over the limit they are.
        var severity = r.SpeedKmh <= _config.SpeedMediumThreshold
            ? Severity.Medium
            : Severity.High;

        return new DrivingEvent
        {
            VehicleId = r.VehicleId,
            DriverId  = r.DriverId,
            EventType = EventType.Speeding,
            Timestamp = r.Timestamp,
            SpeedKmh  = r.SpeedKmh,
            Latitude  = r.Latitude,
            Longitude = r.Longitude,
            Severity  = severity,
            Details   = $"Speed {r.SpeedKmh:F1} km/h exceeded limit of {_config.SpeedLimitKmh} km/h"
            // '$"..."' is a C# interpolated string — like Python's f-strings.
            // ':F1' formats a double to 1 decimal place.
        };
    }

    private DrivingEvent? CheckHarshBraking(TelematicsReading prev, TelematicsReading curr)
    {
        var drop = prev.SpeedKmh - curr.SpeedKmh; // positive = deceleration
        if (drop <= _config.HarshBrakingDropKmh)
            return null;

        return new DrivingEvent
        {
            VehicleId = curr.VehicleId,
            DriverId  = curr.DriverId,
            EventType = EventType.HarshBraking,
            Timestamp = curr.Timestamp,
            SpeedKmh  = curr.SpeedKmh,
            Latitude  = curr.Latitude,
            Longitude = curr.Longitude,
            Severity  = drop > 50 ? Severity.High : Severity.Medium,
            Details   = $"Speed dropped {drop:F1} km/h in {(curr.Timestamp - prev.Timestamp).TotalSeconds:F1}s"
        };
    }

    private DrivingEvent? CheckRapidAcceleration(TelematicsReading prev, TelematicsReading curr)
    {
        var gain = curr.SpeedKmh - prev.SpeedKmh; // positive = acceleration
        if (gain <= _config.RapidAccelGainKmh)
            return null;

        return new DrivingEvent
        {
            VehicleId = curr.VehicleId,
            DriverId  = curr.DriverId,
            EventType = EventType.RapidAcceleration,
            Timestamp = curr.Timestamp,
            SpeedKmh  = curr.SpeedKmh,
            Latitude  = curr.Latitude,
            Longitude = curr.Longitude,
            Severity  = gain > 40 ? Severity.High : Severity.Medium,
            Details   = $"Speed gained {gain:F1} km/h in {(curr.Timestamp - prev.Timestamp).TotalSeconds:F1}s"
        };
    }
}
