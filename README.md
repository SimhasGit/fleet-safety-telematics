# Fleet Safety Telematics Event Processor

A full-stack telematics pipeline: upload raw vehicle GPS/speed data → detect unsafe driving events → view on a live dashboard.

---

## Quick Start (copy-paste, top to bottom)

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js 20+](https://nodejs.org/)
- That's it. No database install — SQLite is file-based and created automatically.

---

### Step 1 — Start the Backend API

Open a terminal and run:

```bash
cd backend/FleetSafety.Api
dotnet run
```

Expected output:
```
Now listening on: http://localhost:5000
Application started.
```

- **API:** http://localhost:5000
- **Swagger UI (interactive docs):** http://localhost:5000/swagger

> The database file (`FleetSafety.db`) is created automatically on first run. No setup needed.

---

### Step 2 — Start the Frontend

Open a **second terminal** and run:

```bash
cd frontend
npm install
npm run dev
```

Expected output:
```
VITE ready in ~500ms
Local: http://localhost:5173/
```

- **Dashboard:** http://localhost:5173

---

### Step 3 — Load the Sample Data

1. Open **http://localhost:5173** in your browser
2. Click **"Choose File"** and select `sample_data/telematics.csv`
3. Click **"Upload & Process"**

Result: **1,000 readings processed → 212 safety events detected** across 5 vehicles and 5 drivers.

The dashboard will populate with:
- **Summary cards** — total events broken down by type
- **Bar chart** — events over time
- **Map** — every event plotted at its exact GPS location (auto-zoomed to fit)
- **Events table** — filterable by vehicle, driver, event type, and date

---

### Step 4 — Run the Tests

```bash
cd backend
dotnet test
```

All tests should pass. These cover the rules engine: boundary values, severity bands, vehicle isolation, gap filtering.

---

## Architecture

```
CSV Upload (sample_data/telematics.csv)
       ↓
[FleetSafety.Core]  — pure C#, zero I/O dependencies
  EventProcessorService  ← detects Speeding, HarshBraking, RapidAcceleration
       ↓
[FleetSafety.Api]  — ASP.NET Core 8 REST API
  /api/ingest      POST  — CSV upload → rules engine → persist
  /api/events      GET   — paginated, filterable event list
  /api/dashboard   GET   — summary stats, top drivers, events over time
  /api/vehicles    GET   — vehicle list
  EF Core + SQLite (auto-migrated on startup)
       ↓
[Frontend]  — React 18 + Vite + TypeScript
  SummaryCards · EventsChart · EventsMap (Leaflet) · EventsTable
```

**Key design principle:** `FleetSafety.Core` has zero dependencies on ASP.NET or EF Core — it's pure business logic. This makes it unit-testable without a database, and reusable in a real-time streaming pipeline (Kafka, Azure Event Hub) without changes.

---

## Tech Stack

| Layer | Technology |
|---|---|
| Backend | ASP.NET Core 8, C# |
| ORM | Entity Framework Core 8 (SQLite for dev; swap to SQL Server with one line) |
| CSV Parsing | CsvHelper |
| API Docs | Swagger / OpenAPI |
| Tests | xUnit + FluentAssertions |
| Frontend | React 18 + Vite + TypeScript |
| Maps | Leaflet + OpenStreetMap (no API key needed) |
| Charts | Recharts |

---

## Project Structure

```
fleet-safety-telematics/
├── sample_data/
│   └── telematics.csv              ← 1,000 rows, 5 vehicles, Mysore/Bengaluru GPS
├── backend/
│   ├── FleetSafety.Core/           ← Pure domain: models + rules engine
│   ├── FleetSafety.Api/            ← ASP.NET Core API + EF Core + controllers
│   └── FleetSafety.Tests/          ← xUnit tests for the rules engine
├── frontend/
│   └── src/
│       ├── components/             ← SummaryCards, EventsChart, EventsMap, EventsTable
│       ├── hooks/useApi.ts         ← Axios wrapper for all API calls
│       └── types/api.ts            ← TypeScript interfaces
└── docs/
    └── INTERVIEW_GUIDE.md          ← Architecture decisions, Q&A, scaling plan
```

---

## Switching to SQL Server

The project is built to plug into SQL Server with minimal changes:

1. In `backend/FleetSafety.Api/FleetSafety.Api.csproj`, replace:
   ```xml
   <PackageReference Include="Microsoft.EntityFrameworkCore.Sqlite" Version="8.0.0" />
   ```
   with:
   ```xml
   <PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" Version="8.0.0" />
   ```

2. In `backend/FleetSafety.Api/appsettings.json`, replace the connection string:
   ```json
   "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=FleetSafetyDb;Trusted_Connection=True"
   ```

3. In `Program.cs`, replace `options.UseSqlite(...)` with `options.UseSqlServer(...)`.

4. Regenerate migrations:
   ```bash
   cd backend/FleetSafety.Api
   dotnet ef migrations add InitialCreate
   dotnet ef database update
   ```

---

## GitHub

**Repository:** https://github.com/SimhasGit/fleet-safety-telematics

**Deep dive:** See [`docs/DESIGN.md`](docs/DESIGN.md) for architecture decisions, rules engine explanation, and data model rationale.
