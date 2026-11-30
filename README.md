# STOM Solution - Hybrid 3-Project Architecture

This is the STOM solution implementing a **Blazor WebAssembly hybrid 3-project architecture** for tournament scoring and management.

## Solution Structure

```text
STOM/
├── STOM.API/                 ← ASP.NET Core REST + Admin API (Port 5022)
│   ├── Controllers/
│   │   ├── GamesController.cs       (Scorer endpoints)
│   │   └── AdminController.cs       (SuperAdmin endpoints)
│   ├── Models/
│   ├── Data/
│   │   └── StomDbContext.cs         (EF Core DbContext)
│   └── Services/
│       ├── AuditService.cs          (Log admin operations)
│       ├── BracketGenerator.cs       (Planned - not yet exposed via API)
│       └── PlayerImportService.cs    (Planned - not yet exposed via API)
│
├── STOM.App/                 ← Blazor WASM PWA (Port 5049)
│   ├── Pages/
│   │   ├── Index.razor              (Home & Role Selection)
│   │   ├── Scorer/
│   │   │   └── GameScore.razor      (Score entry UI)
│   │   ├── Admin/
│   │   │   └── Dashboard.razor      (Admin dashboard)
│   │   └── SuperAdmin/
│   │       └── AdminConsole.razor   (Admin console + audit logs)
│   ├── Services/
│   │   ├── ApiConfiguration.cs      (Dynamic API URL resolution)
│   │   ├── ApiService.cs
│   │   ├── AdminApiService.cs
│   │   ├── AuthService.cs
│   │   └── SyncService.cs
│   └── Models/
│
├── STOM.Database/            ← SQL Server scripts
│   ├── Tables/
│   ├── Views/
│   ├── StoredProcedures/
│   └── Scripts/
│
└── STOM.slnx                 ← Modern solution file
```

## Architectural Highlights

### Why Hybrid 3-Project?

- **3 projects** instead of 4 (simpler management)
- **Single Blazor app** for all roles (Scorer, Admin, SuperAdmin)
- **Code reuse** across all layers
- **Audit trail** for all admin operations
- **Role-based authorization** (Scorer, Admin, SuperAdmin)

**Future features (planned but not yet implemented):**
- Offline scoring support with IndexedDB queue + API sync
- PWA installation to home screen

### Technology Stack

- **Backend**: ASP.NET Core 11 (REST API)
- **Frontend**: Blazor WebAssembly (PWA for all roles)
- **Database**: SQL Server 2025 LocalDB
- **Auth**: Role-based (Scorer, Admin, SuperAdmin)

## Development Workflow

### Step 1: Restore & Build

```powershell
cd C:\Source\Repos\STOM
dotnet restore
dotnet build
```

### Step 2: Setup Database

**Use EF Core Migrations (Authoritative Source)**

```powershell
cd C:\Source\Repos\STOM\STOM.API
dotnet ef database update
```

The database schema is managed entirely through Entity Framework migrations in `STOM.API/Migrations/`. All schema changes must go through the migration system.

**📖 See [SCHEMA_SYNCHRONIZATION.md](./SCHEMA_SYNCHRONIZATION.md) for detailed schema documentation.**

### Step 3: Run API & App

**Terminal 1 - API (Port 5022)**:

```powershell
cd C:\Source\Repos\STOM\STOM.API
dotnet run
# → http://localhost:5022
# → Swagger: http://localhost:5022/swagger/index.html
# → Scalar: http://localhost:5022/scalar/v1
```

**Terminal 2 - Blazor App (Port 5049)**:

```powershell
cd C:\Source\Repos\STOM\STOM.App
dotnet run
# → http://localhost:5049
# → Automatically resolves API URLs based on current host
```

### Step 4: Access the Application

1. Open browser → <http://localhost:5049>
2. Choose role (Scorer, Admin, or SuperAdmin)
3. Navigate to corresponding UI:
   - **Scorer**: Enter scores
   - **Admin**: View dashboards and standings
   - **SuperAdmin**: Access admin console and audit logs

### Remote and LAN Access

The app automatically detects and resolves the correct API URL:

- **Localhost access**: Uses `http://localhost:5022` for API
- **LAN access** (10.x, 192.168.x, 172.16-31.x): Uses current host IP with port 5022
- **Remote access**: Uses current hostname/IP with port 5022
- **No code changes required** — the browser's actual URL is used to determine how to reach the API

**Example**: If you access the app from `http://192.168.1.100:5049`, it automatically uses `http://192.168.1.100:5022` for the API.


## API Endpoints

### Scorer Endpoints (Public - Always Available)

```text
GET    /api/games              - List all games
GET    /api/games/{id}         - Get game details
POST   /api/games/{id}/scores  - Add score to game
```

### Admin Endpoints (SuperAdmin Only - Audited)

```text
POST   /api/admin/competitions/create              - Create competition
POST   /api/admin/competitions/{id}/brackets       - Generate brackets
POST   /api/admin/players/import-bulk              - Import players
POST   /api/admin/scores/{id}/correction           - Correct score
GET    /api/admin/audit-logs                       - Get audit logs
GET    /api/admin/audit-logs?since={date}          - Get logs since date
```

## Key Features

✅ **Role-Based UI**: Single app, different interfaces based on login role  
✅ **Admin Auditing**: Every admin operation logged with timestamp, user, IP  
✅ **Input Validation**: Server-side validation for all requests (Section 8)  
✅ **Security Hardening**: Sensitive information protection, error handling (Section 9)  
✅ **Shared Models**: Common C# classes across API and app (no DTOs needed)  

**Implemented Features:**
✅ Offline Scoring (IndexedDB queue + sync)
✅ PWA Installation (service worker)  

**Currently Planned (Not Yet Implemented):**
⏳ Advanced Authentication (JWT/OAuth)  
⏳ Bracket Generation (semi-automated seeding)  
⏳ Player Import (CSV bulk upload)  

## Configuration

### Connection String (STOM.API/appsettings.json)

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=STOM_DB;Integrated Security=true;"
  }
}
```

### API Base URL (STOM.App/Program.cs)

```csharp
builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri("http://localhost:5022") });
```

## Development Phases

| Phase   | Focus                           | Status      |
|---------|---------------------------------|-------------|
| Phase 0 | Solution structure & projects   | ✅ Complete |
| Phase 1 | API development & models        | ✅ Complete |
| Phase 2 | Scorer UI & offline support     | ⏳ Next     |
| Phase 3 | Admin UI & dashboards           | ⏳ Next     |
| Phase 4 | SuperAdmin console & audit logs | ⏳ Next     |
| Phase 5 | Testing & deployment            | ⏳ Next     |

## Offline behavior

**Status: Planned, not yet implemented**

Offline support is currently disabled. Future implementation will include:
- Offline score queue stored in IndexedDB
- Synchronization when connectivity returns
- Service worker for offline capability (development-only or when enabled)

Currently, the application requires online connectivity to function.

## Security Model

### Authentication

**Status: Demo only, production authentication not yet implemented**

- Currently uses in-memory role selection (Scorer, Admin, SuperAdmin)
- No login mechanism enforced at the API
- Production implementation planned: JWT token or ASP.NET Core Identity

### Authorization

**Status: Client-side only, server-side enforcement not yet implemented**

- Client-side role checks determine UI visibility
- API endpoints do not enforce authorization (no [Authorize] attributes yet)
- Production implementation required:
  - [Authorize] attributes on protected controllers
  - Role policies for each endpoint
  - 401 Unauthorized for missing authentication
  - 403 Forbidden for insufficient permissions

### Audit Logging

All admin operations logged to AuditLogs table with:

- Timestamp (UTC)
- Action (Create, Update, Delete, etc.)
- PerformedBy (User identifier)
- EntityId (affected record ID)
- Details (operation details)
- IpAddress (request source)

## Database Design

### Core Tables

- **Games**: Tournament games
- **Scores**: Individual scores entered by scorers
- **Tournaments**: Competitions
- **Players**: Users with assigned roles
- **AuditLogs**: Immutable record of admin operations

### Indexes

- Timestamp (DESC) on AuditLogs for fast query
- PerformedBy on AuditLogs for user activity tracking
- GameId (FK) on Scores for game lookup

## Testing Checklist

**Current Implementation Status:**

- [x] Scorer: Enter and submit scores (online only)
- [x] Admin: View dashboards and game standings (read-only)
- [x] SuperAdmin: View audit logs (read-only)
- [ ] Offline support: Score queue and synchronization (planned)
- [ ] PWA installation to home screen (planned)
- [ ] Authentication enforcement at API (planned)
- [ ] Authorization policies on protected endpoints (planned)
- [ ] Bracket generation and player import (backend services exist, not exposed via API)
- [ ] Offline: Verify pending queue survives refresh and syncs on reconnect
- [ ] Security: Verify admin endpoints require SuperAdmin role
- [ ] Audit: Verify all admin operations logged

## Troubleshooting

### API won't start

```powershell
# Kill any process on port 5022
Get-Process | Where-Object {$_.Name -match "dotnet"} | Stop-Process -Force
```

### Database connection failed

```powershell
# Verify LocalDB is running
sqllocaldb info
sqllocaldb start mssqllocaldb

# Recreate database
sqlcmd -S "(localdb)\mssqllocaldb" -i STOM.Database\Scripts\001-CreateDatabase.sql
```

### Blazor app won't load

```powershell
# Clear browser cache
# Ctrl+Shift+Delete → Clear all cache
# Then refresh http://localhost:5049
```

## Next Steps

1. Run `dotnet restore` to restore all NuGet packages
2. Execute database setup scripts in STOM.Database/Scripts/
3. Start STOM.API in Terminal 1
4. Start STOM.App in Terminal 2
5. Open <http://localhost:5049> and begin testing

## References

- [Blazor WebAssembly Documentation](https://docs.microsoft.com/en-us/aspnet/core/blazor/webassembly)
- [ASP.NET Core REST API Design](https://docs.microsoft.com/en-us/azure/architecture/best-practices/api-design)
- [Entity Framework Core](https://docs.microsoft.com/en-us/ef/core/)
- [SQL Server LocalDB](https://docs.microsoft.com/en-us/sql/database-engine/configure-windows/sql-server-express-localdb)

---

**Architecture**: Hybrid 3-Project (STOM.API + STOM.App + STOM.Database)  
**Status**: Phase 0 Complete, Phase 1-5 Ready for Implementation  
**Last Updated**: November 9, 2026
