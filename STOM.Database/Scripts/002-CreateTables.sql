-- STOM.Database/Scripts/002-CreateTables.sql
-- Create all tables in proper dependency order
-- 
-- SCHEMA AUTHORITY: This script is synchronized with EF Core migrations.
-- If making changes here, also update:
--   1. Models in STOM.API/Models/
--   2. EF migrations in STOM.API/Migrations/
-- 
-- Table Dependencies (order matters for foreign keys):
--   1. AuditLogs, Competitions, Players, Tournaments (no deps)
--   2. Games (depends on Competitions, Tournaments)
--   3. Scores (depends on Games)

USE STOM_DB;
GO

-- ========================================
-- Independent Tables (no dependencies)
-- ========================================

-- AuditLogs table (admin operations)
CREATE TABLE AuditLogs (
    Id INT PRIMARY KEY IDENTITY(1,1),
    Action NVARCHAR(MAX) NOT NULL,
    EntityId INT,
    PerformedBy NVARCHAR(450) NOT NULL,
    Timestamp DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    Details NVARCHAR(MAX) NOT NULL,
    IpAddress NVARCHAR(MAX) NOT NULL
);

CREATE INDEX IX_AuditLogs_PerformedBy ON AuditLogs(PerformedBy);
CREATE INDEX IX_AuditLogs_Timestamp ON AuditLogs(Timestamp DESC);
GO

-- Competitions table
CREATE TABLE Competitions (
    Id INT PRIMARY KEY IDENTITY(1,1),
    Name NVARCHAR(MAX) NOT NULL,
    Date DATETIME2 NOT NULL,
    Status NVARCHAR(MAX) NOT NULL
);
GO

-- Players table
CREATE TABLE Players (
    Id INT PRIMARY KEY IDENTITY(1,1),
    Name NVARCHAR(MAX) NOT NULL,
    Email NVARCHAR(MAX) NOT NULL,
    Role NVARCHAR(MAX) NOT NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE()
);
GO

-- Tournaments table
CREATE TABLE Tournaments (
    Id INT PRIMARY KEY IDENTITY(1,1),
    Name NVARCHAR(MAX) NOT NULL,
    Date DATETIME2 NOT NULL,
    Status NVARCHAR(MAX) NOT NULL
);
GO

-- ========================================
-- Dependent Tables (with foreign keys)
-- ========================================

-- Games table (depends on Competitions, Tournaments)
CREATE TABLE Games (
    Id INT PRIMARY KEY IDENTITY(1,1),
    Name NVARCHAR(MAX) NOT NULL,
    CreatedAt DATETIME2 NOT NULL,
    CompetitionId INT,
    TournamentId INT,
    FOREIGN KEY (CompetitionId) REFERENCES Competitions(Id) ON DELETE CASCADE,
    FOREIGN KEY (TournamentId) REFERENCES Tournaments(Id) ON DELETE CASCADE
);

CREATE INDEX IX_Games_CompetitionId ON Games(CompetitionId);
CREATE INDEX IX_Games_TournamentId ON Games(TournamentId);
GO

-- Scores table (depends on Games)
CREATE TABLE Scores (
    Id INT PRIMARY KEY IDENTITY(1,1),
    GameId INT NOT NULL,
    Value INT NOT NULL,
    CreatedAt DATETIME2 NOT NULL,
    FOREIGN KEY (GameId) REFERENCES Games(Id) ON DELETE CASCADE
);

CREATE INDEX IX_Scores_GameId ON Scores(GameId);
GO
