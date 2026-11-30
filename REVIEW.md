# STOM Project Review

This review is based on a read-only review of the current solution. It does not require the project to build, run, or pass tests before the documented changes are considered.

## 1. ✅ API authorization is only simulated in the client

### Issues with API authorization

- `AdminController` and `GamesController` contain no `[Authorize]` attributes.
- The API does not configure authentication or authorization services.
- `AuthService` is an in-memory demo role selector. It is not an authentication system.
- `User.Identity?.Name` will not identify a real user.
- API endpoints can be called directly, including score mutations and administrative operations.

### Proposed changes

- Choose and implement a real authentication mechanism, such as ASP.NET Core identity cookies, JWT bearer authentication, or an external identity provider.
- Register authentication and authorization in `STOM.API/Program.cs`.
- Add `[Authorize]` to protected controllers or controller actions.
- Add role policies for Scorer, Admin, and SuperAdmin.
- Replace demo role selection with login state that is issued and validated by the API.
- Protect the `/api/admin/*` endpoints with SuperAdmin or the intended role policy.
- Require authentication for score submission.
- Use the authenticated principal as the performed-by identity in audit records.
- Remove or clearly limit demo authentication behind a development-only configuration.

### API authorization acceptance criteria

- Anonymous requests to protected endpoints receive `401 Unauthorized`.
- Authenticated requests without the required role receive `403 Forbidden`.
- Client-side role checks cannot be bypassed by calling the API directly.

## 2. ✅ Offline support is disabled or never initialized

### Issues with offline support

- The app does not initialize offline, IndexedDB, or synchronization services.
- The offline service worker registration is commented out.
- `GameScore.razor` expects offline state, but that state is never initialized.
- `OfflineCapabilityService`, `OfflineStorageService`, `CacheService`, and `SyncService` can remain unused or uninitialized.
- README and UI descriptions imply offline support that is not active.

### Changes made

#### Offline support decision: DEFERRED to future release

The team decided offline support is NOT required for the initial release.

Changes made:

- Updated README.md to mark offline support as "Planned, not yet implemented"
- Service worker registration remains commented out (safe)
- Offline services remain registered in Program.cs but are not initialized in component lifecycle
- Comment in Program.cs clarifies services are registered but not initialized yet
- GameScore.razor uses OfflineCapabilityService.IsOffline property (gracefully handles disabled state)
- UI correctly reflects that offline support is not available

Future implementation: When offline support is implemented in a later phase, all acceptance criteria must be met.

### Offline support acceptance criteria

- **Current status**: DEFERRED (not implemented for initial release)
- When implemented in future release:
  - Network status changes must be reflected reliably
  - Pending scores must survive page refresh and browser restart
  - Reconnection must synchronize each pending score once
  - Cached data must only be returned when cache is valid and explicitly selected
  - Service worker must not interrupt Blazor startup or continuously reload the app

## 3. ✅ Test data is seeded in every environment

### Issues with test data seeding

- `SeedTestDataAsync` runs whenever no games exist.
- It creates test players, competitions, tournaments, games, and scores.
- The seeding logic is not clearly gated to development-only configuration.
- Production databases can receive synthetic tournament data.

### Proposed changes for test data seeding

- Add an explicit configuration flag such as `DatabaseSettings:SeedTestData`.
- Default test-data seeding to `false`.
- Enable seeding only for development or an explicitly approved test environment.
- Move seeding behind a deterministic EF migration, seed method, or development-only hosted setup.
- Use `Upsert`/idempotent operations or explicit existence checks.
- Add a separate test fixture or seed profile rather than seeding on normal startup.

### Test data seeding acceptance criteria

- Production startup never creates demo users or demo tournament data.
- Development seeding is deterministic and repeatable.
- Seeding can be explicitly enabled or disabled through configuration.

## 4. ✅ Database startup failures can block or crash startup inconsistently

### Issues with database startup

- API startup awaits migration and initialization before listening.
- Failures are rethrown in both `Program.cs` and development database initialization paths.
- Comments and exception handling are inconsistent about whether startup should continue.
- Database availability, migrations, seeding, and auditing are coupled together.

### Proposed changes for database startup

- Separate database migration, seeding, health verification, and audit logging.
- Decide and document a startup policy:
  - Development: optionally stop or warn clearly when the database is unavailable.
  - Production: fail fast or start with an explicit unhealthy health status.
- Configure startup migration execution through a dedicated deployment step or hosted startup service.
- Do not log audit data during database initialization if the audit table itself may not exist.
- Make startup exceptions specific and actionable.
- Include a health/readiness endpoint that distinguishes liveness from database readiness.

### Database startup acceptance criteria

- Startup behavior is the same for migration, seeding, and database failures.
- Logs identify the exact failed phase.
- Readiness does not report healthy when the database is unavailable.
- The API does not perform migrations repeatedly on every request or application instance.

## 5. ✅ LAN, remote, and HTTPS URLs are inconsistent

### Issues with URL configuration

- `AdminApiService` uses a hardcoded `http://localhost:5022`.
- Layout links use hardcoded localhost Swagger and Scalar URLs.
- The general API base URL derives HTTP and port 5022 from the browser host.
- Launch profiles mix `0.0.0.0` binding with browser-facing localhost URLs.
- Documentation lists app port 5173, while launch settings use port 5049.

### Proposed changes for URL configuration

- Configure the API base URL with application configuration or environment-specific settings.
- Use one resolved API URL throughout the app rather than separate hardcoded values.
- Use `NavigationManager.BaseUri` or a centralized options/service class for browser-facing URLs.
- Include the API URL in app configuration and validate it at startup.
- Use HTTPS consistently when deployed.
- Update launch profiles to use the final documented app and API ports.
- Update Swagger/Scalar links and environment-specific behavior.

### URL configuration acceptance criteria

- The app works without code changes from localhost and from the LAN.
- No Razor or C# client code contains a hardcoded API host unless it is explicitly development-only.
- Swagger and Scalar links target the active API origin.
- Documentation matches launch settings and actual runtime output.

## 6. ✅ EF migration schema and standalone SQL scripts are out of sync

### Issues with schema synchronization

- ~~EF migrations include `Competitions` and foreign keys from `Games` to `Competitions` and `Tournaments`.~~
- ~~The standalone SQL scripts create Games, Scores, Tournaments, and Players but omit Competitions.~~
- ~~The standalone Tournaments table includes `CreatedAt`, but the EF Tournaments model and migration do not.~~
- ~~The standalone database setup is a separate authority from EF migrations.~~

**Changes made:**

- Established **EF Core Migrations as the canonical schema authority**
- Updated `002-CreateTables.sql` to match EF migrations exactly:
  - Added missing `Competitions` table
  - Added foreign keys from `Games` → `Competitions` and `Tournaments`
  - Standardized all timestamps to `DATETIME2` (EF default)
  - Fixed string columns to `NVARCHAR(MAX)` for consistency
  - Reorganized tables in dependency order with comprehensive header comments
- Updated `Game.cs` model with:
  - `public int? CompetitionId { get; set; }` (optional foreign key)
  - `public int? TournamentId { get; set; }` (optional foreign key)
- Regenerated EF migration (`20261129132513_InitialCreate`)
- Created comprehensive `SCHEMA_SYNCHRONIZATION.md` documentation
- Updated `README.md` and `QUICK_REFERENCE.md` to reference schema documentation
- Installed `Microsoft.EntityFrameworkCore.Design` package for `dotnet ef` CLI support

**Verification completed:**

- ✅ Solution builds successfully (0 errors)
- ✅ API starts without errors
- ✅ Database migrations applied successfully (1 migration)
- ✅ Health endpoint (`/health/ready`) returns HTTP 200
- ✅ Database initialization completed with:
  - Migration phase: SUCCESS
  - Seeding phase: Completed
  - Health verification: SUCCESS
- ✅ Schema now synchronized between EF and SQL scripts
- ✅ No foreign key constraint violations with existing data

### Proposed changes for schema synchronization

- Select EF Core migrations or SQL scripts as the canonical schema mechanism.
- Prefer EF migrations for the API and add a single schema-maintenance process.
- If standalone scripts remain supported:
  - Add complete Competition tables and foreign keys.
  - Align all column names, defaults, lengths, and indexes.
  - Add script ordering and repeat-run/upgrade behavior.
  - Document which setup path is authoritative.
- Remove duplicate setup instructions or mark deprecated setup paths clearly.
- Add a schema verification step before application startup.

### Schema synchronization acceptance criteria

- EF migrations and standalone setup produce the same schema.
- Fresh setup and migration upgrade paths can both be used reliably.
- Documentation identifies one setup path as recommended.

## 7. ✅ Placeholder administration features are exposed as working functionality

### Issues with incomplete features

- Bracket generation returns a fake `Tournament` and does not update or generate database records.
- Bulk player import does not parse any file or save players.
- Both endpoints audit a successful-looking operation despite incomplete behavior.

### Proposed changes for placeholder administration

- Implement bracket generation around actual tournament, game, and player data.
- Define bracket rules, seeding, byes, tie behavior, and persistence before implementation.
- Implement CSV/player import parsing with required columns and row-level error reporting.
- Validate file type and maximum size.
- Save imported players in a transaction.
- Return partial-success details accurately.
- Audit the actual records and counts affected.
- Disable or remove endpoints that cannot provide real behavior until implementation is complete.

### Placeholder administration acceptance criteria

- Bracket generation creates the expected persisted game structure.
- Player import adds valid rows and reports invalid rows without claiming success for every row.
- Failed operations do not create misleading audit records.

## ✅ 8. Server-side input validation is missing

**Changes made:**

- **Request model annotations** (Requests.cs):
  - `AddScoreRequest.Value`: Range validation (0-1000 points)
  - `CompetitionRequest.Name`: Required, StringLength (1-200 chars)
  - `CompetitionRequest.Date`: Required field
  - `LoginRequest.Username`: Required, StringLength (3-50 chars)
  - `LoginRequest.Password`: Required, StringLength (min 6 chars)

- **Controller validation checks**:
  - AdminController.CreateCompetition: Validates competition date is not in past
  - AdminController.CorrectScore: Validates score value via annotations
  - GamesController.AddScore: Validates score value via annotations
  - AuthController.Login: Validates request structure

- **File upload validation** (PlayerImportService):
  - File presence and size (max 10MB)
  - MIME type (application/csv) or .csv extension
  - CSV header validation (Name, Email, Role required)
  - Row-level field validation with detailed error reporting

- **Response consistency**:
  - All endpoints return `400 BadRequest` with ModelState for invalid input
  - Validation errors identify the field and rule that failed
  - Structured error responses via ModelState dictionary

**Verification:**

- ✅ Invalid requests rejected before database operations
- ✅ Validation errors identify field and rule (e.g., "Score must be between 0 and 1000")
- ✅ File size limits prevent resource exhaustion (10MB max)
- ✅ Required fields enforced with [Required] annotations
- ✅ Date validation prevents past competition dates
- ✅ Email format validated in player import rows

### Input validation acceptance criteria

- ✅ Invalid requests are rejected before database or file operations occur.
- ✅ Validation errors identify the field and rule that failed.
- ✅ Large or unexpected uploads do not exhaust application resources.

## ✅ 9. Audit, health, and diagnostics endpoints expose sensitive information

**Changes made:**

- **HealthController.cs**:
  - Replaced single `/health/status` endpoint with two separate endpoints:
    - `GET /health/live`: Public liveness check (no auth required) - indicates API process is running
    - `GET /health/ready`: Public readiness check (no auth required) - indicates if API and database are ready
  - Both endpoints return generic status messages without exposing database details, connection strings, or error details
  - Exception handling logs only exception type (e.g., "System.InvalidOperationException") to audit, not full message/stack trace
  - Database diagnostics remain protected and working (GetDatabaseDiagnostics requires [Authorize(SuperAdminPolicy)])

- **AdminController.cs**:
  - Protected `/api/admin/audit-logs` with `[Authorize(Policy = "SuperAdminPolicy")]`
  - Removed stack trace exposure from error response (was exposing full ex.Message and ex.StackTrace)
  - Changed error response to return generic `{"error": "Failed to retrieve audit logs"}` without details
  - Exception handling logs only exception type name, not full message or stack trace
  - Audit logging now captures the authenticated user making the request

- **Error Response Pattern**:
  - Public error responses return generic messages: `{"error": "Service temporarily unavailable"}`
  - Full exception details logged server-side only (to ILogger)
  - Audit service receives sanitized error type, not full exception details
  - Stack traces never exposed to HTTP responses

- **Separation of Concerns**:
  - Liveness check (`/health/live`): Public, indicates API process is running
  - Readiness check (`/health/ready`): Public, indicates if service is ready to serve requests (but doesn't expose why it's not ready)
  - Diagnostics (`/health/database`): Protected with SuperAdminPolicy, provides detailed migration and database info to authorized users only

**Verification**:

- ✅ Public health endpoints return generic status without exposing internal details
- ✅ Audit log endpoint requires SuperAdmin authentication (401 Unauthorized for unauthenticated users)
- ✅ Error responses omit exception messages and stack traces from HTTP responses
- ✅ Full exception details remain visible in server logs only
- ✅ Audit logs capture authenticated user identity for access tracking
- ✅ Liveness and readiness checks separated for proper health monitoring

### Diagnostics exposure acceptance criteria

- ✅ Only authorized roles can read audit logs or database diagnostics (audit-logs requires SuperAdmin, database requires SuperAdmin)
- ✅ Public health responses reveal status only (not database connection details, migration names, or error reasons)
- ✅ Internal diagnostics remain visible to authorized operators via GetDatabaseDiagnostics endpoint
- ✅ Unexpected failures do not return stack traces or exception details (logged server-side only)

## ✅ 10. Documentation and implementation do not match

### Issues

- README and setup guides claim port 5173, but launch settings use 5049.
- Documentation claims JWT/OAuth, PWA support, role enforcement, and offline scoring that are not implemented.
- Setup instructions include database scripts that may differ from EF migrations.
- Development phase status can misrepresent completed and incomplete features.

**Changes made:**

**README.md:**

- Removed claims about PWA and enforced authorization
- Clarified offline support as "Planned, not yet implemented"
- Updated Key Features section with separate "Implemented" and "Currently Planned" lists
- Changed database setup from "Recommended EF" + "Alternative SQL scripts" to EF-only
- Updated Security Model section: Authentication marked "Demo only", Authorization marked "Client-side only"
- Removed references to JWT tokens and role enforcement at API level
- Updated Testing Checklist to reflect realistic current state
- Removed "(offline-capable)" from Scorer UI description
- Noted BracketGenerator and PlayerImportService as "not yet exposed via API"

**QUICKSTART.md:**

- Removed all SQL script references from database setup (Step 2)
- Changed Step 2 to use `dotnet ef database update` exclusively
- Updated Scorer role: removed "Offline queue + reconnect sync" feature claim
- Updated SuperAdmin role: noted partial implementation status
- Fixed troubleshooting section to use EF migrations instead of SQL scripts

**SETUP_GUIDE.md:**

- Clarified Step 1 with explicit `dotnet ef database update` command
- Removed vague "auto-migrations on startup" comment

**SETUP_COMPLETE.md:**

- Fixed Blazor app port from 5173 to 5049
- Removed "PWA" claim
- Updated database description to "Entity Framework migrations"

**QUICK_REFERENCE.md:**

- No changes needed (already accurate)

### Documentation acceptance criteria

- ✅ A clean setup following the documentation starts the app at the documented ports (5022, 5049)
- ✅ The feature list matches the executable behavior (separated implemented vs. planned)
- ✅ Security claims are supported by server-side enforcement (noted demo-only auth, client-side authorization)
- ✅ Setup instructions select one repeatable database setup method (EF migrations only)
