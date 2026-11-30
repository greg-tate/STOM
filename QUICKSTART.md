# Quick Start Guide - STOM

Complete getting-started guide with setup, troubleshooting, and development reference.

## 📋 Prerequisites

- **.NET 11** (or latest version)
- **SQL Server LocalDB** (included with Visual Studio or SQL Server Express)
- **Two terminal windows** (or IDE terminals)
- Visual Studio 2022 / VS Code (optional)

---

## 🚀 Get Running in 5 Minutes

### Step 1: Verify .NET Installation

```powershell
dotnet --version
# Should show 11.0.x or higher
```

### Step 2: Setup Database (Run Once)

```powershell
cd C:\Source\Repos\STOM\STOM.API

# Apply Entity Framework migrations (creates database and schema)
dotnet ef database update

# Verify database was created
sqlcmd -S "(localdb)\mssqllocaldb" -d STOM_DB -Q "SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE='BASE TABLE' ORDER BY TABLE_NAME;"
```

**Note**: The database is created automatically on first `dotnet ef database update`. All schema changes go through EF migrations in `STOM.API/Migrations/`.

### Step 3: Start STOM.API (Terminal 1)

```powershell
cd C:\Source\Repos\STOM\STOM.API
dotnet run
```

**Expected Output**:
```
Building...
Now listening on: http://localhost:5022
Application started. Press Ctrl+C to shut down.
```

### Step 4: Start STOM.App (Terminal 2)

```powershell
cd C:\Source\Repos\STOM\STOM.App
dotnet run
```

**Expected Output**:
```
Building...
Now listening on: http://localhost:5049
Application started. Press Ctrl+C to shut down.
```

### Step 5: Open in Browser

- Open: **http://localhost:5049**
- Choose a role: Scorer, Admin, or SuperAdmin
- Click "Go to [Role]" to see role-specific UI

---

## 🎯 What You'll See

### Scorer Role
- **URL**: http://localhost:5049/score/1
- **Features**: Enter scores for games, offline queue support
- **Status**: Fully working

### Admin Role
- **URL**: http://localhost:5049/admin/dashboard
- **Features**: View game standings, score analytics
- **Status**: Fully working

### SuperAdmin Role
- **URL**: http://localhost:5049/superadmin/console
- **Features**: View audit logs, server diagnostics
- **Status**: Fully working

---

## 🔌 API Endpoints

| Method | Endpoint | Purpose |
|--------|----------|---------|
| GET | `/api/games` | List all games |
| GET | `/api/games/{id}` | Get game details |
| POST | `/api/games/{id}/scores` | Add score to game |
| GET | `/api/admin/audit-logs` | View audit logs (SuperAdmin) |
| GET | `/health/live` | Liveness check |
| GET | `/health/ready` | Readiness check |

### Test with cURL

```powershell
# Get all games
curl http://localhost:5022/api/games

# Add a score to game 1 (value 100)
curl -X POST http://localhost:5022/api/games/1/scores `
  -H "Content-Type: application/json" `
  -d '{"value": 100}'

# Check API health
curl http://localhost:5022/health/live
```

---

## 📚 Documentation

| File | Purpose |
|------|---------|
| [README.md](./README.md) | Full architecture overview |
| [REVIEW.md](./REVIEW.md) | Implementation status of all requirements |
| [docs/SCHEMA_SYNCHRONIZATION.md](./docs/SCHEMA_SYNCHRONIZATION.md) | Database schema authority & setup |
| [docs/OFFLINE_CONFIGURATION.md](./docs/OFFLINE_CONFIGURATION.md) | Offline features configuration |
| [PLAYWRIGHT.md](./PLAYWRIGHT.md) | Playwright testing setup and troubleshooting |

---

## 🏗️ Project Structure

```
STOM/
├── STOM.API/              ← REST API (port 5022)
│   ├── Controllers/       (GamesController, AdminController)
│   ├── Models/            (Game, Score, Tournament, Player)
│   ├── Services/          (AuditService, DatabaseInitializationService)
│   ├── Data/              (StomDbContext, DbInitializer)
│   ├── Migrations/        (EF Core migrations)
│   └── Program.cs         (API configuration, authentication, CORS)
│
├── STOM.App/              ← Blazor WASM App (port 5049)
│   ├── Pages/             (Index, Scorer, Admin, SuperAdmin)
│   ├── Services/          (ApiService, AuthService, OfflineCapabilityService)
│   ├── Components/        (Shared Blazor components)
│   ├── Models/            (Client-side models)
│   ├── Layout/            (MainLayout.razor)
│   └── wwwroot/           (Static files, appsettings.json)
│
├── STOM.Database/         ← Reference SQL scripts (deprecated, use EF)
│   └── Scripts/           (Synchronized with EF migrations)
│
├── docs/                  ← Documentation
│   ├── SCHEMA_SYNCHRONIZATION.md
│   └── OFFLINE_CONFIGURATION.md
│
└── STOM.sln               ← Solution file
```

---

## 🌐 Ports and URLs

| Service | Port | URL | Purpose |
|---------|------|-----|---------|
| STOM.API | 5022 | http://localhost:5022 | REST API |
| STOM.App | 5049 | http://localhost:5049 | Blazor WASM App |
| Swagger | 5022 | http://localhost:5022/swagger/index.html | API documentation |
| Scalar | 5022 | http://localhost:5022/scalar/v1 | Alternative API docs |

---

## 🔧 Essential Commands

```powershell
# Setup database (one-time)
cd C:\Source\Repos\STOM\STOM.API
dotnet ef database update

# Start development (Terminal 1: API)
cd C:\Source\Repos\STOM\STOM.API
dotnet run

# Start development (Terminal 2: App)
cd C:\Source\Repos\STOM\STOM.App
dotnet run

# Build entire solution
cd C:\Source\Repos\STOM
dotnet build

# Create a new migration
cd C:\Source\Repos\STOM\STOM.API
dotnet ef migrations add YourMigrationName

# View database (SQL Server)
sqlcmd -S "(localdb)\mssqllocaldb" -d STOM_DB
> SELECT * FROM Games;
> GO

# Restore packages
dotnet restore

# Clean build artifacts
dotnet clean
```

---

## 🐛 Troubleshooting

### "Cannot connect to database"

```powershell
# Check LocalDB status
sqllocaldb info mssqllocaldb

# If not running, start it
sqllocaldb start mssqllocaldb

# In STOM.API, reapply migrations
cd C:\Source\Repos\STOM\STOM.API
dotnet ef database update
```

### "Port 5022 already in use"

```powershell
# Find and kill process using that port
$proc = Get-Process | Where-Object {$_.Name -eq "dotnet"}
$proc | Stop-Process -Force

# Or change port in: STOM.API\Properties\launchSettings.json
```

### "Blazor app won't load"

```powershell
# Clear browser cache
# Press Ctrl+Shift+Delete → select "All time" → Clear all

# Then restart STOM.App and refresh browser
```

### "API not responding"

```powershell
# Verify API is running on port 5022
netstat -ano | findstr :5022

# If not listed, start the API in Terminal 1
```

### "EF migration errors"

```powershell
# Check applied migrations
cd C:\Source\Repos\STOM\STOM.API
dotnet ef migrations list

# Remove last migration (if not applied)
dotnet ef migrations remove

# Reset database to clean state
dotnet ef database update 0
dotnet ef database update
```

---

## 🌐 LAN and Remote Access

The app automatically resolves the correct API base URL based on the browser's host:

- **From localhost**: Uses `http://localhost:5022`
- **From LAN (10.x, 192.168.x, 172.16-31.x)**: Uses current IP:5022
- **From remote**: Uses hostname/IP:5022

No code changes required—the app detects and adapts automatically.

---

## 💡 Key Concepts

| Term | Meaning |
|------|---------|
| **WASM** | WebAssembly (runs in browser) |
| **LocalDB** | Local SQL Server instance |
| **EF Migrations** | Authoritative schema version control |
| **AuditLog** | Immutable record of admin actions |
| **Role-Based Auth** | Different UIs for Scorer/Admin/SuperAdmin |
| **Service Worker** | Offline resource caching |
| **IndexedDB** | Browser persistent storage |

---

## ⚡ Common Workflows

### Add a New Game

1. **API**: Add game to database via admin endpoint
2. **UI (Admin)**: Game appears on dashboard
3. **UI (Scorer)**: Game available for scoring

### Submit a Score Offline

1. **Network**: Go offline (DevTools → Throttling → Offline)
2. **App**: Submit score—queued in IndexedDB
3. **Network**: Reconnect
4. **App**: Score auto-syncs to API

### View Audit Logs

1. **Role**: SuperAdmin
2. **URL**: http://localhost:5049/superadmin/console
3. **View**: Complete audit trail of all admin actions

---

## 🧪 Testing

For Playwright test setup and configuration, see [PLAYWRIGHT.md](./PLAYWRIGHT.md).

```powershell
# Run all tests
npm test

# Run specific test file
npx playwright test tests/section-8-core-validation.spec.ts

# Debug tests
npx playwright test --debug
```

---

## 📖 Next Steps

1. **Explore the code**:
   - API endpoints: `STOM.API/Controllers/`
   - Blazor pages: `STOM.App/Pages/`
   - Business logic: `STOM.API/Services/`

2. **Add sample data**:
   - SuperAdmin: Create a competition
   - Admin: View standings
   - Scorer: Enter scores

3. **Test offline features**:
   - Go offline via DevTools
   - Submit scores
   - Reconnect and verify sync
   - See [docs/OFFLINE_CONFIGURATION.md](./docs/OFFLINE_CONFIGURATION.md) for details

4. **Deploy**:
   - API → Azure App Service / AWS EC2
   - App → Azure Static Web Apps / GitHub Pages
   - Database → Azure SQL Database / AWS RDS

---

## 🎓 Learning Resources

- [Blazor WebAssembly Docs](https://docs.microsoft.com/aspnet/core/blazor/webassembly)
- [ASP.NET Core REST API Design](https://docs.microsoft.com/azure/architecture/best-practices/api-design)
- [Entity Framework Core](https://docs.microsoft.com/ef/core/)
- [SQL Server LocalDB](https://docs.microsoft.com/sql/database-engine/configure-windows/sql-server-express-localdb)

---

## ❓ Getting Help

1. Check [REVIEW.md](./REVIEW.md) for feature status
2. Check [README.md](./README.md) for architecture details
3. Check [docs/](./docs/) for feature-specific guides
4. Review terminal error messages carefully—they often indicate the exact issue

---

**Happy coding!** 🚀
