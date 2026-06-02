# Design Notes — Fleet Safety Telematics Event Processor

---

## 1. Problem Statement

Fleet safety managers need to identify risky driving behaviour (speeding, harsh braking, rapid acceleration) from raw GPS/speed telemetry, then review and coach drivers before incidents happen.

This project implements the complete pipeline: **ingest → detect → store → present**. It covers rules-based event detection, persistence, REST API, and a live dashboard.

---

## 2. Architecture Diagram

```
                  ┌─────────────────────────────────────────────┐
                  │              Browser / Fleet Manager         │
                  │          React Dashboard (Vite + TS)         │
                  │  Summary Cards │ Events Table │ Map │ Chart  │
                  └──────────────────────┬──────────────────────┘
                                         │ HTTP/JSON
                                         ▼
                  ┌─────────────────────────────────────────────┐
                  │         ASP.NET Core Web API (.NET 8)        │
                  │  /api/ingest  /api/events  /api/dashboard    │
                  │  /api/vehicles  /api/drivers   + Swagger     │
                  └──────┬──────────────────────────┬───────────┘
                         │                          │
               CSV upload │                         │ EF Core queries
                         ▼                          ▼
          ┌──────────────────────┐    ┌──────────────────────────┐
          │  FleetSafety.Core    │    │  SQLite (FleetSafety.db) │
          │  Rules Engine        │    │  Vehicles  Drivers       │
          │  (pure C#, no I/O)  │    │  DrivingEvents           │
          │  Speeding            │    │  + 2 non-clustered       │
          │  HarshBraking        │    │    indexes               │
          │  RapidAcceleration   │    └──────────────────────────┘
          └──────────────────────┘
```

---

## 3. Tech Decisions & Trade-offs

### .NET 8 / C# over Python or Node.js
**Chosen because:** The job description explicitly lists C# as the primary language. Enterprise telematics platforms need strong typing, excellent SQL Server/SQLite integration, and mature async support — .NET delivers all three.
**Trade-off:** Python would have been faster to prototype, but typing gaps and weaker ORM tooling made it the wrong choice for this JD.

### Rules Engine as a pure, isolated service
**Chosen because:** Keeping the event-detection logic in `FleetSafety.Core` with no database or HTTP dependency means every code path is unit-testable without mocking. The same engine can be reused in a real-time streaming pipeline (Kafka, Azure Event Hub) without any changes.
**Trade-off rejected:** Inline event detection inside the controller is the obvious shortcut — it would have made the code untestable and mixed concerns.

### Entity Framework Core (code-first) over raw ADO.NET / Dapper
**Chosen because:** EF Core's migrations give a reproducible, version-controlled schema. The LINQ-to-SQL abstraction lets me switch from SQLite to Azure SQL with one connection string change — the models and migrations are provider-agnostic.
**Trade-off:** Raw SQL (Dapper) gives more control over query plans, at the cost of migration tooling and typed LINQ queries.

### SQLite for local development
**Chosen because:** Zero install — no SQL Server LocalDB, no Docker. The `.db` file is created automatically on first run. The EF Core schema (tables, indexes, FKs) is identical regardless of provider.
**Production path:** Swap `Microsoft.EntityFrameworkCore.Sqlite` → `Microsoft.EntityFrameworkCore.SqlServer` and update the connection string. One line change. The JD lists SQL Server — this project is architected to plug in instantly.

### React + Vite + TypeScript over Angular
**Chosen because:** React has a shallower learning curve, a larger ecosystem (react-leaflet, recharts), and TypeScript gives compile-time safety. Vite's dev server starts in under 500 ms.
**Trade-off:** Angular would have matched the JD equally, but its boilerplate (modules, decorators, RxJS) is harder to explain confidently without deeper experience.

### Leaflet + OpenStreetMap over Google Maps
**Chosen because:** No API key, no billing account, free for any use. Leaflet is the industry standard for open-source mapping. The map auto-fits to the actual GPS coordinates of the loaded events — it's not hardcoded to any city.

---

## 4. Data Model

### Tables

**Vehicles** (`VehicleId` PK, `RegistrationNumber`, `Make`, `Model`)
**Drivers** (`DriverId` PK, `Name`)
**DrivingEvents** (`Id` PK auto-increment, `VehicleId` FK, `DriverId` FK, `EventType`, `Timestamp`, `SpeedKmh`, `Latitude`, `Longitude`, `Severity`, `Details`)

### Why string PKs for Vehicle and Driver?
The vehicle's GPS unit or compliance device already has a unique device ID. Using that as the PK avoids a surrogate key that maps to nothing meaningful, and makes cross-system joins simpler (ELD system, dashcam system) because they all reference the same ID.

### Indexes

| Index | Column | Purpose |
|---|---|---|
| `IX_DrivingEvents_VehicleId` | `VehicleId` | `GET /api/events?vehicleId=V001` filters by vehicle. Without this, a full table scan. |
| `IX_DrivingEvents_Timestamp` | `Timestamp` | Date-range filters (`from`/`to`) and `ORDER BY Timestamp DESC` both use this. |

Both indexes are non-clustered. The clustered index is on `Id` (the PK). A clustered index on `Timestamp` would make inserts slower because rows would be physically reordered — for a write-heavy ingest pipeline that's not worth it.

### Enum storage
Both `EventType` and `Severity` are stored as strings (`"Speeding"`, not `0`) via EF Core's `HasConversion<string>()`. This makes the database human-readable and survives enum reordering without a data migration.

**Important:** EF Core cannot translate `.ToString()` on C# enums to SQL. The fix used throughout this project: filter using the parsed enum directly (`e.EventType == parsedEnum`), and project enum values to strings in memory after `ToListAsync()`.

---

## 5. API Design

| Method | Route | Purpose | Key decisions |
|---|---|---|---|
| POST | `/api/ingest` | Accept CSV, run rules engine, persist, return summary | Accepts `multipart/form-data`; returns counts for demo-friendliness |
| GET  | `/api/events` | Paginated, filterable event list | All filters are optional query params; EF builds the WHERE clause dynamically |
| GET  | `/api/vehicles` | List vehicles | Allows the dashboard to build filter dropdowns |
| GET  | `/api/drivers` | List drivers | Same |
| GET  | `/api/dashboard/summary` | Aggregate counts + top risky drivers + events over time | Three DB queries run concurrently with `Task.WhenAll` |

**Why REST and not GraphQL?** REST is simpler to explain, simpler to Swagger-document, and sufficient for the five fixed query shapes this dashboard needs.

---

## 6. How the Rules Engine Works

The engine is in `FleetSafety.Core.Services.EventProcessorService`. It is a stateless class with one public method: `Process(IEnumerable<TelematicsReading>) → IReadOnlyList<DrivingEvent>`.

**Step 1 — Group by vehicle.** Readings are grouped by `VehicleId` so consecutive-pair checks never bleed across two different vehicles.

**Step 2 — Sort by time.** Within each vehicle group, readings are sorted ascending by `Timestamp`, guaranteeing `prev` and `curr` are genuinely in order.

**Step 3 — Apply rules:**

| Rule | Logic | Threshold | Reasoning |
|---|---|---|---|
| Speeding | `SpeedKmh > 110` | 110 km/h | Most Indian state highways have 100 km/h limits; 110 adds a buffer. Severity: 110–125 → Medium, >125 → High. |
| Harsh Braking | Speed drop between two consecutive readings `> 30 km/h` within `≤ 10 s` | 30 km/h / 10 s | A physically realistic emergency brake from 80→40 km/h in 4 s; slow ramp-downs (traffic lights) don't cross this. |
| Rapid Acceleration | Speed gain between two consecutive readings `> 25 km/h` within `≤ 10 s` | 25 km/h / 10 s | Threshold slightly lower than braking because dangerous acceleration builds more gradually. |

**Gap check:** If two consecutive readings are more than 10 seconds apart, the pair is skipped. This handles GPS signal loss, tunnels, or vehicle stops.

**Thresholds live in `RulesConfig`** — a plain C# class injected into the service. Any threshold can be overridden in a test without touching business code.

---

## 7. Testing Approach

Unit tests are in `FleetSafety.Tests` using **xUnit** and **FluentAssertions**.

**Why test the rules engine specifically?** The rules engine is the only component with complex conditional logic. A off-by-one in the speeding threshold or a vehicle isolation bug would silently produce wrong data. Unit tests catch these before they reach a demo.

| Test | What it proves |
|---|---|
| Speed = 110 → no event | Boundary: at-the-limit is safe |
| Speed = 111 → Speeding | Boundary: one over triggers |
| Speed = 124 → Medium severity | Threshold band is correct |
| Speed = 130 → High severity | Upper band is correct |
| Clean ramp-down (10 km/h in 5s) → no braking event | False-positive check |
| Sharp drop (35 km/h in 4s) → HarshBraking | True-positive |
| Readings 15s apart → no braking event | Gap filter works |
| Two vehicles — no bleed-across | Vehicle isolation is correct |
| Empty input → empty output | Edge case |
| Custom config (limit = 90) → triggers at 95 | Config injection works |

---

## 8. What I'd Build Next to Scale This

1. **Real-time streaming.** Replace CSV upload with an Azure Event Hub (or Kafka) consumer. Each GPS unit sends readings as events; the rules engine processes them as they arrive, not in batches.
2. **Driver scoring.** Aggregate events over a rolling 30-day window into a score (0–100) per driver. Managers rank and coach based on trend, not just raw counts.
3. **Geofencing.** Flag when a vehicle leaves an approved zone. Requires storing polygons and doing point-in-polygon checks on each reading.
4. **Authentication + roles.** JWT auth with two roles: `Manager` (all drivers) and `Driver` (own events only). ASP.NET Core policy-based auth handles this cleanly.
5. **Azure deployment.** API → Azure App Service, DB → Azure SQL, CI/CD → GitHub Actions deploys on merge to `main`.
6. **Duplicate ingest prevention.** Add a unique index on `(VehicleId, Timestamp, EventType)` and use conditional insert logic to safely re-upload the same CSV without creating duplicate events.

---

## Common Questions & Answers

**Q: Why did you index `Timestamp`?**
A: The events table will grow continuously in production. The dashboard filters by date range on nearly every query. Without an index, the DB does a full table scan. A non-clustered index on `Timestamp` lets it seek directly to the relevant range. I chose non-clustered because the clustered index on `Id` already keeps rows ordered by insert time, and a second clustered index isn't possible.

**Q: Why did you index `VehicleId`?**
A: The most common query pattern is "show me all events for vehicle V001." Without an index, that's a full scan of millions of rows. The index makes it a seek.

**Q: How would you handle 10,000 readings per second?**
A: The current batch-CSV approach wouldn't survive that. I'd move to a message queue (Azure Event Hub or Kafka), run multiple stateless rules-engine workers consuming from the queue, and write events to the DB in bulk inserts. The rules engine is already stateless — nothing changes there. The DB would need partitioning by `Timestamp` and read replicas for the dashboard.

**Q: What happens if two events fire on the same reading?**
A: Intentional and valid. A reading can be both speeding AND followed by harsh braking — those are two independent violations. The engine adds both to the output list. The dashboard aggregates them separately, which is correct for a safety audit.

**Q: Why separate `FleetSafety.Core` from `FleetSafety.Api`?**
A: `Core` has zero dependencies on ASP.NET, EF Core, or any I/O framework. This means it can be tested without spinning up a database, reused in a background worker, or deployed as an Azure Function — without modification. It's the Dependency Inversion Principle: high-level business rules don't depend on low-level infrastructure.

**Q: What is the trade-off of storing enums as strings in the DB?**
A: Slightly more storage and slightly slower string comparison. The benefits: the database is readable without a lookup table, adding a new enum value doesn't require a migration to renumber integers, and the JSON API surface remains stable even if the C# enum order changes.

**Q: How do you prevent duplicate events if the same CSV is uploaded twice?**
A: Currently the API doesn't deduplicate — each upload creates new events. A production fix would add a unique index on `(VehicleId, Timestamp, EventType)` and use conditional insert logic (EF Core `ExecuteSqlRaw` or `AddOrUpdate`). Alternatively, hash each reading on ingest and reject duplicates at the application layer.

**Q: Why SQLite and not SQL Server LocalDB?**
A: SQLite is file-based, cross-platform, and requires zero installation — ideal for demos and development on any OS. The EF Core models, migrations, and all application code are provider-agnostic. Switching to SQL Server is one line in the `.csproj` (package reference) and one line in `appsettings.json` (connection string). The JD lists SQL Server — this project is built to plug in instantly.
