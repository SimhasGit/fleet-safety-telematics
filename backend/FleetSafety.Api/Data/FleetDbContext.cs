// EF Core is .NET's built-in ORM — like Hibernate in Java or SQLAlchemy in Python.
using FleetSafety.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace FleetSafety.Api.Data;

/// <summary>
/// The DbContext is the bridge between your C# objects and the SQL database.
/// EF Core uses it to generate migrations and run queries.
/// </summary>
public class FleetDbContext : DbContext
{
    // Constructor passes options up to the base class (connection string lives there).
    public FleetDbContext(DbContextOptions<FleetDbContext> options) : base(options) { }

    // DbSet<T> = a table. EF Core maps each property here to a database table.
    public DbSet<DrivingEvent> DrivingEvents { get; set; }
    public DbSet<Vehicle>      Vehicles      { get; set; }
    public DbSet<Driver>       Drivers       { get; set; }

    /// <summary>
    /// OnModelCreating lets you configure the schema — indexes, constraints,
    /// composite keys — using the Fluent API (code, not attributes).
    ///
    /// Interview talking point: "I added these indexes because the dashboard
    /// filters events by VehicleId and sorts by Timestamp. Without an index,
    /// SQL Server would do a full table scan on every request."
    /// </summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // --- DrivingEvent configuration ---
        modelBuilder.Entity<DrivingEvent>(entity =>
        {
            // Store the enum as its string name ("Speeding") rather than an integer.
            // This makes the database human-readable without a lookup table.
            entity.Property(e => e.EventType)
                  .HasConversion<string>();

            entity.Property(e => e.Severity)
                  .HasConversion<string>();

            // Non-clustered index on VehicleId — used by GET /api/events?vehicleId=...
            entity.HasIndex(e => e.VehicleId)
                  .HasDatabaseName("IX_DrivingEvents_VehicleId");

            // Non-clustered index on Timestamp — used for date-range filtering and sorting
            entity.HasIndex(e => e.Timestamp)
                  .HasDatabaseName("IX_DrivingEvents_Timestamp");

            // Define FK relationships explicitly (EF can infer them but explicit is clearer)
            entity.HasOne(e => e.Vehicle)
                  .WithMany(v => v.Events)
                  .HasForeignKey(e => e.VehicleId)
                  .HasPrincipalKey(v => v.VehicleId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Driver)
                  .WithMany(d => d.Events)
                  .HasForeignKey(e => e.DriverId)
                  .HasPrincipalKey(d => d.DriverId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // --- Vehicle configuration ---
        modelBuilder.Entity<Vehicle>(entity =>
        {
            entity.HasKey(v => v.VehicleId); // string PK
        });

        // --- Driver configuration ---
        modelBuilder.Entity<Driver>(entity =>
        {
            entity.HasKey(d => d.DriverId); // string PK
        });
    }
}
