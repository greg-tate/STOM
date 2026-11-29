# STOM Database Schema Synchronization

## Overview

This document defines the **canonical schema authority** and synchronization rules for the STOM database.

**SCHEMA AUTHORITY: EF Core Migrations are the authoritative schema definition.**

---

## Schema Architecture

### Tables (in dependency order)

```
1. AuditLogs (independent)
   - Admin operation audit trail
   - No foreign keys
   - Indexes: PerformedBy, Timestamp (DESC)

2. Competitions (independent)
   - Tournament competitions
   - No foreign keys
   - 1:Many → Games

3. Players (independent)
   - Player registry
   - No foreign keys
   - Used for role-based access control

4. Tournaments (independent)
   - Tournament structure
   - No foreign keys
   - 1:Many → Games

5. Games (depends on Competitions, Tournaments)
   - Individual games within competitions/tournaments
   - Foreign keys: CompetitionId?, TournamentId?
   - 1:Many → Scores
   - Indexes: CompetitionId, TournamentId

6. Scores (depends on Games)
   - Individual scores submitted during games
   - Foreign key: GameId (required)
   - Indexes: GameId
```

### Column Specifications

| Table | Column | Type | Nullable | Default | Constraints |
|-------|--------|------|----------|---------|-------------|
| AuditLogs | Id | INT | No | Identity(1,1) | PK |
| AuditLogs | Action | NVARCHAR(MAX) | No | - | - |
| AuditLogs | EntityId | INT | Yes | - | - |
| AuditLogs | PerformedBy | NVARCHAR(450) | No | - | Indexed |
| AuditLogs | Timestamp | DATETIME2 | No | GETUTCDATE() | Indexed DESC |
| AuditLogs | Details | NVARCHAR(MAX) | No | - | - |
| AuditLogs | IpAddress | NVARCHAR(MAX) | No | - | - |
| Competitions | Id | INT | No | Identity(1,1) | PK |
| Competitions | Name | NVARCHAR(MAX) | No | - | - |
| Competitions | Date | DATETIME2 | No | - | - |
| Competitions | Status | NVARCHAR(MAX) | No | - | - |
| Players | Id | INT | No | Identity(1,1) | PK |
| Players | Name | NVARCHAR(MAX) | No | - | - |
| Players | Email | NVARCHAR(MAX) | No | - | - |
| Players | Role | NVARCHAR(MAX) | No | - | - |
| Players | CreatedAt | DATETIME2 | No | GETUTCDATE() | - |
| Tournaments | Id | INT | No | Identity(1,1) | PK |
| Tournaments | Name | NVARCHAR(MAX) | No | - | - |
| Tournaments | Date | DATETIME2 | No | - | - |
| Tournaments | Status | NVARCHAR(MAX) | No | - | - |
| Games | Id | INT | No | Identity(1,1) | PK |
| Games | Name | NVARCHAR(MAX) | No | - | - |
| Games | CreatedAt | DATETIME2 | No | - | - |
| Games | CompetitionId | INT | Yes | - | FK → Competitions.Id |
| Games | TournamentId | INT | Yes | - | FK → Tournaments.Id |
| Scores | Id | INT | No | Identity(1,1) | PK |
| Scores | GameId | INT | No | - | FK → Games.Id (Cascade Delete) |
| Scores | Value | INT | No | - | - |
| Scores | CreatedAt | DATETIME2 | No | - | - |

---

## Setup Paths

### Path 1: EF Core Migrations (RECOMMENDED - Authoritative)

**Use this path in development and production.**

```powershell
cd C:\Source\Repos\STOM

# 1. Restore packages
dotnet restore

# 2. Build solution
dotnet build

# 3. Apply migrations to database
cd STOM.API
dotnet ef database update
```

**Advantages:**
- ✅ Single source of truth (C# models + EF migrations)
- ✅ Repeatable and version-controlled
- ✅ Integrates with CI/CD pipelines
- ✅ Schema changes tracked in git history
- ✅ Automatic schema verification at startup

---

### Path 2: Standalone SQL Scripts (Deprecated - Reference Only)

**Use this path ONLY for initial database setup outside of .NET tooling.**

The standalone SQL scripts (`STOM.Database/Scripts/`) are NOW synchronized with EF migrations.

```powershell
# 1. Create database
sqlcmd -S "(localdb)\mssqllocaldb" -i STOM.Database\Scripts\001-CreateDatabase.sql

# 2. Create tables (synchronized with EF migrations)
sqlcmd -S "(localdb)\mssqllocaldb" -d STOM_DB -i STOM.Database\Scripts\002-CreateTables.sql

# 3. Seed test data (optional, development only)
sqlcmd -S "(localdb)\mssqllocaldb" -d STOM_DB -i STOM.Database\Scripts\003-SeedData.sql
```

**When to use:**
- Initial database provisioning outside .NET
- Manual database inspection/debugging
- Database documentation reference

**Important:** After using SQL scripts, you MUST run `dotnet ef database update` to ensure EF migrations are properly tracked.

---

## Making Schema Changes

### For EF Core Changes (Recommended)

1. **Update the C# model** in `STOM.API/Models/`
   ```csharp
   public class MyModel
   {
       public int Id { get; set; }
       public string NewField { get; set; } = string.Empty;
   }
   ```

2. **Create a migration**
   ```powershell
   cd STOM.API
   dotnet ef migrations add AddNewField
   ```

3. **Review the migration** in `STOM.API/Migrations/`
   - Verify column types, constraints, and indexes
   - Adjust if needed before applying

4. **Apply to database**
   ```powershell
   dotnet ef database update
   ```

5. **Sync standalone SQL scripts** (optional)
   - Update `STOM.Database/Scripts/002-CreateTables.sql` to reflect the new schema
   - Add comments documenting when the change was made
   - Update this document

### For SQL Script Changes (Not Recommended)

1. **Never modify standalone scripts if EF migrations exist**
2. **If you must update scripts:**
   - Also update the corresponding C# model
   - Create an EF migration to match
   - Document why both were changed
   - Verify both produce identical schemas

---

## Schema Verification

### Manual Verification

```powershell
# Connect to database
sqlcmd -S "(localdb)\mssqllocaldb" -d STOM_DB

# View all tables
> SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE';

# View table columns
> SELECT COLUMN_NAME, DATA_TYPE, IS_NULLABLE FROM INFORMATION_SCHEMA.COLUMNS 
  WHERE TABLE_NAME = 'Games';

# View foreign keys
> SELECT * FROM INFORMATION_SCHEMA.REFERENTIAL_CONSTRAINTS;

# View indexes
> SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID('Games');
```

### Automated Verification

The API includes startup verification:

```csharp
// In Program.cs
var canConnect = await db.Database.CanConnectAsync();
var appliedMigrations = (await db.Database.GetAppliedMigrationsAsync()).ToList();
```

Health endpoints verify schema integrity:
- `GET /health/live` - API is running
- `GET /health/ready` - Database is connected and migrations applied

---

## Troubleshooting

### Schema Mismatch Error

**Symptom:** "The model backing the DbContext has changed..."

**Solution:**
```powershell
cd STOM.API

# Remove all existing migrations
dotnet ef migrations remove --force

# Recreate migrations from current models
dotnet ef migrations add InitialCreate

# Apply to database
dotnet ef database update
```

### Foreign Key Constraint Errors

**Symptom:** "Cannot insert value that does not exist in related table"

**Cause:** Incorrect dependency order or missing parent record

**Solution:**
1. Verify foreign key definitions in `StomDbContext.OnModelCreating()`
2. Ensure parent tables are created before child tables
3. Use `dotnet ef migrations script` to review SQL order

### Database Lock / File Access

**Symptom:** "Process cannot access file because it is being used by another process"

**Solution:**
```powershell
# Stop any running API instances
Get-Process dotnet | Stop-Process -Force

# Then retry the migration
cd STOM.API
dotnet ef database update
```

---

## Version History

| Version | Date | Changes |
|---------|------|---------|
| 1.0 | 2026-11-29 | Synchronized EF migrations with SQL scripts. EF Core designated as authoritative. |

---

## See Also

- [REVIEW.md](./REVIEW.md) - Section 6: Schema Synchronization
- [QUICK_REFERENCE.md](./QUICK_REFERENCE.md) - Database commands
- `STOM.API/Models/` - EF Core entity models
- `STOM.API/Migrations/` - EF Core migrations (authoritative)
- `STOM.Database/Scripts/` - SQL scripts (reference only)
