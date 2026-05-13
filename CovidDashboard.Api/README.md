# COVID Outbreak Dashboard — .NET 8 Backend

Real-time backend for the Angular COVID Outbreak Dashboard.
Uses **ASP.NET Core SignalR** for live push and **Minimal API** for REST.

---

## Quick Start

```bash
cd CovidDashboard.Api
dotnet run --launch-profile https
```

- REST + Swagger: https://localhost:5001/swagger
- SignalR Hub:    https://localhost:5001/outbreak-hub

---

## Project Structure

```
CovidDashboard.Api/
├── Program.cs                          ← Minimal API, DI, CORS, SignalR wiring
├── CovidDashboard.Api.csproj
├── appsettings.json
├── Properties/
│   └── launchSettings.json             ← http :5000 / https :5001
├── Hubs/
│   └── OutbreakHub.cs                  ← SignalR hub (/outbreak-hub)
├── Models/
│   └── Models.cs                       ← OutbreakRegion, TransmissionEvent,
│                                         DashboardStats, AlertNotification
├── Services/
│   ├── OutbreakDataStore.cs            ← ConcurrentDictionary in-memory store
│   └── OutbreakSimulationService.cs    ← BackgroundService, PeriodicTimer
└── Data/
    └── SeedData.cs                     ← 20 cities from CSV, proportional splits
```

---

## SignalR Event Flow

| Direction       | Method Name       | Trigger          | Payload              |
|-----------------|-------------------|------------------|----------------------|
| Server → Client | `RegionUpdate`    | Every 2 s        | `OutbreakRegion`     |
| Server → Client | `TransmissionEvent` | Every 6 s      | `TransmissionEvent`  |
| Server → Client | `StatsUpdate`     | Every 10 s       | `DashboardStats`     |
| Server → Client | `Alert`           | Every 30 s       | `AlertNotification`  |
| Client → Server | `RequestInitialData` | On connect    | _(no args)_          |
| Server → Caller | `InitialData`     | Response to above| `OutbreakRegion[]`   |

---

## REST Endpoints

| Method | Path                              | Description                        |
|--------|-----------------------------------|------------------------------------|
| GET    | `/api/regions`                    | All 20 city regions                |
| GET    | `/api/regions/{regionId}`         | Single region or 404               |
| GET    | `/api/regions/by-state/{state}`   | Filter by `parentRegion`           |
| GET    | `/api/stats`                      | Current `DashboardStats` snapshot  |
| GET    | `/api/alerts?limit=20`            | Recent alerts, newest first (max 50)|

---

## Angular Wiring — One Change Required

In `src/app/core/services/signalr.service.ts`, update the hub URL:

```typescript
// Before (mock):
.withUrl('https://your-backend-url/outbreak-hub')

// After:
.withUrl('https://localhost:5001/outbreak-hub')
```

Also set `useMockData = false` if you want to disable the mock fallback
while the real backend is running:

```typescript
private useMockData = false;   // ← disable mock simulation
```

---

## JSON Contract (camelCase)

All JSON properties are camelCase. The backend configures:
- SignalR: `JsonNamingPolicy.CamelCase` on the hub protocol
- REST:    `JsonNamingPolicy.CamelCase` on `ConfigureHttpJsonOptions`
- Models:  Explicit `[JsonPropertyName]` attributes as source of truth

### OutbreakRegion
```json
{
  "regionId": "MH-MUMBAI",
  "regionName": "Mumbai",
  "parentRegion": "Maharashtra",
  "totalCases": 4442023,
  "newCasesLast5Min": 1150,
  "severity": "EXTREME",
  "safeToGoOut": false,
  "coordinates": { "lat": 19.076, "lng": 72.8777 },
  "transmissionSource": null,
  "timestamp": "2024-01-15T10:30:00Z",
  "activeCases": 12400,
  "recoveredCases": 4302000,
  "deathCount": 86621,
  "trendDirection": "RISING"
}
```

### Severity Thresholds (totalCases)
| Threshold     | Severity   | safeToGoOut |
|---------------|------------|-------------|
| < 50,000      | LOW        | true        |
| < 100,000     | MODERATE   | true        |
| < 150,000     | HIGH       | false       |
| < 200,000     | CRITICAL   | false       |
| ≥ 200,000     | EXTREME    | false       |

---

## CORS

Configured to allow `http://localhost:4200` with `AllowCredentials()` — this is
required for SignalR's WebSocket upgrade to succeed.

---

## Thread Safety

`OutbreakDataStore` uses `ConcurrentDictionary<string, OutbreakRegion>` for the
region map. `OutbreakSimulationService` injects `IHubContext<OutbreakHub>` (not
the hub directly) so it can broadcast from the background thread safely.
