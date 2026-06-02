// xUnit uses attributes (decorators) to mark test methods — no base class needed.
using FleetSafety.Core.Models;
using FleetSafety.Core.Services;
using FluentAssertions; // gives us .Should().Be(), .Should().HaveCount(), etc.
using Xunit;

namespace FleetSafety.Tests;

/// <summary>
/// Unit tests for the rules engine.
/// Each [Fact] is a single test case. xUnit runs them in isolation.
///
/// Naming convention: MethodName_Scenario_ExpectedResult
/// </summary>
public class EventProcessorTests
{
    // =========================================================================
    // Helpers
    // =========================================================================

    // 'static' means this method belongs to the class, not an instance.
    // Think of it like a @staticmethod in Python.
    private static TelematicsReading Reading(
        string vehicleId,
        string driverId,
        double speedKmh,
        DateTime? timestamp = null,
        double lat = 12.3,
        double lon = 76.6)
    {
        return new TelematicsReading
        {
            VehicleId = vehicleId,
            DriverId  = driverId,
            SpeedKmh  = speedKmh,
            Timestamp = timestamp ?? DateTime.UtcNow,
            Latitude  = lat,
            Longitude = lon
        };
    }

    // Base time so we can easily create readings 5s apart, 10s apart, etc.
    private static readonly DateTime T0 = new DateTime(2024, 6, 1, 8, 0, 0, DateTimeKind.Utc);

    // =========================================================================
    // Speeding tests
    // =========================================================================

    [Fact]
    public void Process_SpeedExactlyAtLimit_NoEvent()
    {
        // Arrange
        var svc = new EventProcessorService();
        var readings = new[] { Reading("V1", "D1", 110.0) };

        // Act
        var events = svc.Process(readings);

        // Assert — exactly at the limit (not over), so no event
        events.Should().BeEmpty("speed at exactly 110 km/h should not trigger speeding");
    }

    [Fact]
    public void Process_SpeedOneOverLimit_SpeedingEventFired()
    {
        var svc = new EventProcessorService();
        var readings = new[] { Reading("V1", "D1", 111.0) };

        var events = svc.Process(readings);

        events.Should().HaveCount(1);
        events[0].EventType.Should().Be(EventType.Speeding);
        events[0].SpeedKmh.Should().Be(111.0);
    }

    [Fact]
    public void Process_Speed124_MediumSeverity()
    {
        // 124 is ≤ 125 (SpeedMediumThreshold), so Medium
        var svc = new EventProcessorService();
        var readings = new[] { Reading("V1", "D1", 124.0) };

        var events = svc.Process(readings);

        events.Should().HaveCount(1);
        events[0].Severity.Should().Be(Severity.Medium);
    }

    [Fact]
    public void Process_Speed130_HighSeverity()
    {
        // 130 > 125 (SpeedMediumThreshold), so High
        var svc = new EventProcessorService();
        var readings = new[] { Reading("V1", "D1", 130.0) };

        var events = svc.Process(readings);

        events.Should().HaveCount(1);
        events[0].Severity.Should().Be(Severity.High);
    }

    [Fact]
    public void Process_EmptyInput_NoEvents()
    {
        var svc = new EventProcessorService();

        // Empty array — C#'s 'Array.Empty' avoids allocating a new array.
        var events = svc.Process(Array.Empty<TelematicsReading>());

        events.Should().BeEmpty();
    }

    // =========================================================================
    // Harsh braking tests
    // =========================================================================

    [Fact]
    public void Process_CleanRampDown_NoHarshBrakingEvent()
    {
        // Drop of 10 km/h in 5 seconds — well below the 30 km/h threshold.
        var svc = new EventProcessorService();
        var readings = new[]
        {
            Reading("V1", "D1", 90.0, T0),
            Reading("V1", "D1", 80.0, T0.AddSeconds(5)),
        };

        var events = svc.Process(readings);

        // No speeding (both < 110), no braking (drop = 10, threshold = 30)
        events.Should().BeEmpty("a gentle ramp-down should not trigger harsh braking");
    }

    [Fact]
    public void Process_SharpDrop_OneHarshBrakingEvent()
    {
        // Drop of 35 km/h in 4 seconds — crosses the 30 km/h threshold.
        var svc = new EventProcessorService();
        var readings = new[]
        {
            Reading("V1", "D1", 100.0, T0),
            Reading("V1", "D1",  65.0, T0.AddSeconds(4)),
        };

        var events = svc.Process(readings);

        events.Should().HaveCount(1);
        events[0].EventType.Should().Be(EventType.HarshBraking);
    }

    [Fact]
    public void Process_ReadingsTooFarApart_NoBrakingEvent()
    {
        // Same speed drop but 15 seconds apart — classified as a data gap, not real braking.
        var svc = new EventProcessorService();
        var readings = new[]
        {
            Reading("V1", "D1", 100.0, T0),
            Reading("V1", "D1",  65.0, T0.AddSeconds(15)), // 15s > MaxGapSeconds (10s)
        };

        var events = svc.Process(readings);

        events.Should().BeEmpty("readings more than MaxGapSeconds apart should not trigger braking");
    }

    // =========================================================================
    // Rapid acceleration tests
    // =========================================================================

    [Fact]
    public void Process_RapidGain_OneRapidAccelEvent()
    {
        // Gain of 30 km/h in 5 seconds — crosses the 25 km/h threshold.
        var svc = new EventProcessorService();
        var readings = new[]
        {
            Reading("V1", "D1", 60.0, T0),
            Reading("V1", "D1", 90.0, T0.AddSeconds(5)),
        };

        var events = svc.Process(readings);

        events.Should().HaveCount(1);
        events[0].EventType.Should().Be(EventType.RapidAcceleration);
    }

    // =========================================================================
    // Multi-vehicle isolation tests
    // =========================================================================

    [Fact]
    public void Process_TwoVehicles_BrakingDoesNotBleedAcrossVehicles()
    {
        // V1 ends at 100 km/h; V2 starts at 60 km/h.
        // If readings were naively sorted together, V1's last + V2's first
        // would look like a 40 km/h drop (enough for harsh braking). Must NOT happen.
        var svc = new EventProcessorService();
        var readings = new[]
        {
            Reading("V1", "D1", 100.0, T0),
            Reading("V2", "D2",  60.0, T0.AddSeconds(3)), // different vehicle!
        };

        var events = svc.Process(readings);

        // Neither vehicle has internal readings that cross any threshold.
        // No speeding (both < 110), no braking, no accel.
        events.Should().BeEmpty("different vehicles must never be compared against each other");
    }

    [Fact]
    public void Process_TwoVehiclesBothSpeedingIndependently_TwoEvents()
    {
        var svc = new EventProcessorService();
        var readings = new[]
        {
            Reading("V1", "D1", 130.0, T0),
            Reading("V2", "D2", 120.0, T0.AddSeconds(1)),
        };

        var events = svc.Process(readings);

        events.Should().HaveCount(2);
        events.Should().OnlyContain(e => e.EventType == EventType.Speeding);
    }

    // =========================================================================
    // Custom config tests
    // =========================================================================

    [Fact]
    public void Process_CustomSpeedLimit_RespectsOverriddenThreshold()
    {
        // Override the limit to 90 km/h — 95 should now trigger.
        var config = new RulesConfig { SpeedLimitKmh = 90.0, SpeedMediumThreshold = 110.0 };
        var svc = new EventProcessorService(config);
        var readings = new[] { Reading("V1", "D1", 95.0) };

        var events = svc.Process(readings);

        events.Should().HaveCount(1);
        events[0].EventType.Should().Be(EventType.Speeding);
    }
}
