namespace FleetSafety.Core.Services;

/// <summary>
/// All rule thresholds in one place so they are easy to tune and test.
/// In production you'd load these from appsettings.json or a database.
///
/// Interview talking point: "I separated the thresholds from the logic so
/// I can write tests with edge-case values without changing business code."
/// </summary>
public class RulesConfig
{
    // --- Speeding -----------------------------------------------------------
    /// Speed must exceed this to fire a Speeding event (km/h).
    public double SpeedLimitKmh       { get; set; } = 110.0;
    /// Speed between SpeedLimitKmh and this → Medium severity.
    public double SpeedMediumThreshold { get; set; } = 125.0;
    // Anything above SpeedMediumThreshold → High severity.

    // --- Harsh Braking ------------------------------------------------------
    /// Deceleration (speed drop) that triggers a HarshBraking event (km/h).
    public double HarshBrakingDropKmh { get; set; } = 30.0;
    /// Maximum seconds between two consecutive readings for braking/accel checks.
    /// Readings further apart than this are likely a gap in data, not real motion.
    public double MaxGapSeconds       { get; set; } = 10.0;

    // --- Rapid Acceleration -------------------------------------------------
    /// Speed increase that triggers a RapidAcceleration event (km/h).
    public double RapidAccelGainKmh   { get; set; } = 25.0;
}
