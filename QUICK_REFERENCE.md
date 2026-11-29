# STOM Quick Reference

## Connection Strings

| Environment | Connection String                                         |
| ----------- | --------------------------------------------------------- |
| Development | `Server=.;Database=STOM_DB_Dev;Integrated Security=true;` |
| Production  | `Server=.;Database=STOM_DB;Integrated Security=true;`     |

---

## API Endpoints

| Method | Endpoint                   | Purpose                      |
| ------ | -------------------------- | ---------------------------- |
| GET    | `/api/games`               | List all games               |
| GET    | `/api/games/{id}`          | Get game details             |
| POST   | `/api/games/{id}/scores`   | Add score to game            |
| GET    | `/api/admin/audit-logs`    | View audit logs (SuperAdmin) |
| GET    | `/api/config/server-info`  | Get server URL configuration |
| GET    | `/health/live`             | Liveness check               |
| GET    | `/health/ready`            | Readiness check              |

---

## Ports and Launch URLs

| Service  | Port | Development URL       |
|----------|------|-----------------------|
| STOM.API | 5022 | http://localhost:5022 |
| STOM.App | 5049 | http://localhost:5049 |

**Swagger UI**: http://localhost:5022/swagger/index.html  
**Scalar API**: http://localhost:5022/scalar/v1  

**Note**: Both http and https ports are configured in `launchSettings.json`.

---

## LAN Access

The app automatically resolves the correct API base URL based on the browser's host:

- **From localhost**: Uses http://localhost:5022
- **From LAN (10.x, 192.168.x, 172.16-31.x)**: Uses the same scheme and host as the browser, with API port 5022
- **From remote**: Same as LAN; uses the actual hostname/IP with port 5022

No code changes required—the app detects the access URL automatically.

---

## Essential Commands

```powershell
# Start API
cd STOM.API && dotnet run

# Start App
cd STOM.App && dotnet run

# Build solution
dotnet build

# Create migration
cd STOM.API && dotnet ef migrations add YourMigrationName

# Apply migrations
dotnet ef database update

# View database
sqlcmd -S "(localdb)\mssqllocaldb" -d STOM_DB_Dev
> SELECT * FROM Games;
> GO
```

---

## Health Checks

```powershell
# Check liveness (always returns 200)
curl http://localhost:5022/health/live

# Check readiness (returns 200 when database is ready, 503 otherwise)
curl http://localhost:5022/health/ready

# Get server configuration
curl http://localhost:5022/api/config/server-info
```

---

## See Also

- [SCHEMA_SYNCHRONIZATION.md](./SCHEMA_SYNCHRONIZATION.md) - Database schema authority & synchronization
- [SETUP_GUIDE.md](SETUP_GUIDE.md) - Detailed setup instructions
- [REVIEW.md](./REVIEW.md) - Project review and requirements

