using Microsoft.EntityFrameworkCore;
using STOM.API.Data;

namespace STOM.API.Services;

/// <summary>
/// Service responsible for initializing the SQL Server database schema
/// and applying Entity Framework Core migrations automatically.
/// </summary>
public class DatabaseInitializationService
{
    private readonly ILogger<DatabaseInitializationService> _logger;
    private readonly IConfiguration _configuration;
    private readonly AuditService _auditService;
    private readonly StomDbContext _context;
    private readonly IServiceProvider _serviceProvider;

    public DatabaseInitializationService(
        ILogger<DatabaseInitializationService> logger,
        IConfiguration configuration,
        AuditService auditService,
        StomDbContext context,
        IServiceProvider serviceProvider)
    {
        _logger = logger;
        _configuration = configuration;
        _auditService = auditService;
        _context = context;
        _serviceProvider = serviceProvider;
    }

    /// <summary>
    /// Initializes the database by applying migrations, seeding data, and verifying health.
    /// Separates concerns: migration (required), seeding (optional), verification (diagnostic).
    /// No audit logging during this phase — audit table may not exist yet.
    /// </summary>
    public async Task InitializeDatabaseAsync(StomDbContext dbContext)
    {
        _logger.LogInformation("========== DATABASE INITIALIZATION START ==========");
        
        try
        {
            var connectionString = _configuration.GetConnectionString("DefaultConnection");
            _logger.LogInformation("Using connection string: {ConnectionString}", 
                MaskConnectionString(connectionString));

            // Phase 1: Apply migrations (must succeed)
            await MigrateSchemaAsync(dbContext);

            // Phase 2: Seed test data (may fail gracefully)
            await SeedTestDataAsync(dbContext);

            // Phase 3: Verify health (diagnostic)
            await VerifyHealthAsync(dbContext);

            _logger.LogInformation("========== DATABASE INITIALIZATION SUCCESS ==========");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "========== DATABASE INITIALIZATION FAILED ==========\n" +
                "Phase: {FailurePhase}\n" +
                "Error: {ErrorMessage}", 
                ex.Data["Phase"] ?? "Unknown", ex.Message);
            
            var failurePolicy = _configuration.GetValue<string>("Startup:DatabaseFailurePolicy") 
                ?? (IsDevelopment() ? "throw" : "warn");

            if (failurePolicy == "throw")
            {
                throw;
            }
            // else: log warning and continue startup
        }
    }

    /// <summary>
    /// Phase 1: Apply pending migrations.
    /// Must succeed for the application to start. No audit logging yet.
    /// </summary>
    private async Task MigrateSchemaAsync(StomDbContext dbContext)
    {
        try
        {
            _logger.LogInformation("--- MIGRATION PHASE START ---");

            var pendingMigrations = (await dbContext.Database.GetPendingMigrationsAsync()).ToList();
            if (pendingMigrations.Count > 0)
            {
                _logger.LogInformation("Found {MigrationCount} pending migrations", pendingMigrations.Count);
                foreach (var migration in pendingMigrations)
                {
                    _logger.LogInformation("  - {MigrationName}", migration);
                }

                _logger.LogInformation("Applying pending migrations...");
                await dbContext.Database.MigrateAsync();
                _logger.LogInformation("All pending migrations applied successfully");
            }
            else
            {
                _logger.LogInformation("No pending migrations. Database schema is up to date");
            }

            var appliedMigrations = (await dbContext.Database.GetAppliedMigrationsAsync()).ToList();
            _logger.LogInformation("Total applied migrations: {AppliedCount}", appliedMigrations.Count);
            _logger.LogInformation("--- MIGRATION PHASE SUCCESS ---");
        }
        catch (Exception ex)
        {
            ex.Data["Phase"] = "MIGRATION";
            _logger.LogError(ex, "Migration phase failed");
            throw;
        }
    }

    /// <summary>
    /// Validates database connectivity and schema integrity.
    /// Useful for health checks.
    /// </summary>
    public async Task<bool> VerifyDatabaseHealthAsync(StomDbContext dbContext)
    {
        try
        {
            _logger.LogInformation("Verifying database health...");
            
            // Test connection
            var canConnect = await dbContext.Database.CanConnectAsync();
            if (!canConnect)
            {
                _logger.LogError("Cannot connect to database.");
                return false;
            }

            _logger.LogInformation("Database connection verified.");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Database health check failed: {ErrorMessage}", ex.Message);
            return false;
        }
    }

    /// <summary>
    /// Gets database information for diagnostics.
    /// </summary>
    public async Task<DatabaseInfo> GetDatabaseInfoAsync(StomDbContext dbContext)
    {
        var info = new DatabaseInfo
        {
            CanConnect = await dbContext.Database.CanConnectAsync(),
            AppliedMigrations = (await dbContext.Database.GetAppliedMigrationsAsync()).ToList(),
            PendingMigrations = (await dbContext.Database.GetPendingMigrationsAsync()).ToList(),
        };

        return info;
    }

    private string MaskConnectionString(string? connectionString)
    {
        if (string.IsNullOrEmpty(connectionString))
            return "(default)";

        // Mask password if present
        if (connectionString.Contains("Password", StringComparison.OrdinalIgnoreCase))
        {
            return connectionString.Replace(
                connectionString.Substring(connectionString.IndexOf("Password", StringComparison.OrdinalIgnoreCase)),
                "Password=***",
                StringComparison.OrdinalIgnoreCase);
        }

        return connectionString;
    }

    private bool IsDevelopment()
    {
        var env = _configuration["ASPNETCORE_ENVIRONMENT"];
        return env?.Equals("Development", StringComparison.OrdinalIgnoreCase) ?? false;
    }

    /// <summary>
    /// Phase 2: Seed test data into the database if configured.
    /// Failures in this phase do not block startup. Audit logging is now safe.
    /// </summary>
    private async Task SeedTestDataAsync(StomDbContext dbContext)
    {
        try
        {
            _logger.LogInformation("--- SEEDING PHASE START ---");

            var seedTestData = _configuration.GetValue<bool>("DatabaseSettings:SeedTestData");
            var allowSeedInNonDevelopment = _configuration.GetValue<bool>("DatabaseSettings:AllowTestDataSeedInNonDevelopment");

            if (!seedTestData)
            {
                _logger.LogInformation("Test data seeding disabled by configuration");
                return;
            }

            if (!IsDevelopment() && !allowSeedInNonDevelopment)
            {
                _logger.LogWarning("Test data seeding is enabled but blocked outside development environment");
                return;
            }

            // Initialize game types first (required)
            var gameTypeService = _serviceProvider.GetRequiredService<GameTypeInitializationService>();
            await gameTypeService.InitializeGameTypesAsync();

            // Only seed if tables are empty
            if (await dbContext.Games.AnyAsync())
            {
                _logger.LogInformation("Database already contains data. Skipping seed");
                return;
            }

            _logger.LogInformation("Seeding test data...");
            var seedBaseDate = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

            // Create test Players
            var player = new Models.Player
            {
                Name = "Test Player 1",
                CreatedAt = seedBaseDate
            };
            await dbContext.Players.AddAsync(player);

            player = new Models.Player
            {
                Name = "Test Player 2",
                CreatedAt = seedBaseDate.AddDays(1)
            };
            await dbContext.Players.AddAsync(player);
            await dbContext.SaveChangesAsync();

            // Create test Competitions
            var competition = new Models.Competition
            {
                Name = "Test Competition 1",
                Date = seedBaseDate,
                Status = "Active"
            };
            await dbContext.Competitions.AddAsync(competition);

            competition = new Models.Competition
            {
                Name = "Test Competition 2",
                Date = seedBaseDate.AddDays(1),
                Status = "Active"
            };
            await dbContext.Competitions.AddAsync(competition);
            await dbContext.SaveChangesAsync();

            // Create test Tournaments
            var tournament = new Models.Tournament
            {
                Name = "Test Tournament 1",
                Date = seedBaseDate,
                Status = "Active"
            };
            await dbContext.Tournaments.AddAsync(tournament);

            tournament = new Models.Tournament
            {
                Name = "Test Tournament 2",
                Date = seedBaseDate.AddDays(1),
                Status = "Active"
            };
            await dbContext.Tournaments.AddAsync(tournament);
            await dbContext.SaveChangesAsync();

            // Create test Games with game types
            var darts = await dbContext.GameTypes.FirstOrDefaultAsync(gt => gt.Name == "Darts");
            if (darts != null)
            {
                Models.Game game = new()
                {
                    Name = "Test Darts Game 1",
                    GameTypeId = darts.Id,
                    CreatedAt = seedBaseDate,
                    Status = "In Progress"
                };
                await dbContext.Games.AddAsync(game);
                await dbContext.SaveChangesAsync();

                List<Models.Score> scores =
                [
                    new() { GameId = game.Id, Value = 50, CreatedAt = seedBaseDate },
                    new() { GameId = game.Id, Value = 45, CreatedAt = seedBaseDate.AddMinutes(1) }
                ];
                await dbContext.Scores.AddRangeAsync(scores);
                await dbContext.SaveChangesAsync();
            }

            // Create test game for 8 Ball
            var eightBall = await dbContext.GameTypes.FirstOrDefaultAsync(gt => gt.Name == "8Ball");
            if (eightBall != null)
            {
                Models.Game game = new()
                {
                    Name = "Test 8Ball Game 1",
                    GameTypeId = eightBall.Id,
                    CreatedAt = seedBaseDate.AddHours(1),
                    Status = "In Progress"
                };
                await dbContext.Games.AddAsync(game);
                await dbContext.SaveChangesAsync();

                List<Models.Score> scores =
                [
                    new() { GameId = game.Id, Value = 5, CreatedAt = seedBaseDate.AddHours(1) },
                    new() { GameId = game.Id, Value = 3, CreatedAt = seedBaseDate.AddHours(1).AddMinutes(1) }
                ];
                await dbContext.Scores.AddRangeAsync(scores);
                await dbContext.SaveChangesAsync();
            }

            _logger.LogInformation("Test data seeded successfully");
            
            // Now audit logging is safe — the audit table exists
            await _auditService.LogAsync("SEED_SUCCESS", null, "System", "Test data seeded successfully including game types");
            _logger.LogInformation("--- SEEDING PHASE SUCCESS ---");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Seeding phase failed: {ErrorMessage}", ex.Message);
            
            try
            {
                await _auditService.LogAsync("SEED_FAILED", null, "System", $"Failed to seed test data: {ex.Message}");
            }
            catch (Exception auditEx)
            {
                _logger.LogError(auditEx, "Failed to log seeding failure to audit service");
            }
            
            // Seeding failures do not block startup
        }
    }

    /// <summary>
    /// Phase 3: Verify database health and log successful initialization.
    /// Diagnostic phase — failures here are logged but do not block startup.
    /// </summary>
    private async Task VerifyHealthAsync(StomDbContext dbContext)
    {
        try
        {
            _logger.LogInformation("--- HEALTH VERIFICATION PHASE START ---");

            var canConnect = await dbContext.Database.CanConnectAsync();
            if (!canConnect)
            {
                _logger.LogError("Database health check failed: cannot connect");
                return;
            }

            var appliedMigrations = (await dbContext.Database.GetAppliedMigrationsAsync()).ToList();
            _logger.LogInformation("Database health verified. Applied migrations: {AppliedCount}", appliedMigrations.Count);

            // Audit the successful initialization
            await _auditService.LogAsync("DATABASE_INIT_SUCCESS", null, "System", 
                $"Database initialization successful with {appliedMigrations.Count} applied migrations");

            _logger.LogInformation("--- HEALTH VERIFICATION PHASE SUCCESS ---");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Health verification phase failed: {ErrorMessage}", ex.Message);
            // Verification failures do not block startup
        }
    }
}

/// <summary>
/// Information about the database and migrations.
/// </summary>
public class DatabaseInfo
{
    public bool CanConnect { get; set; }
    public List<string> AppliedMigrations { get; set; } = new();
    public List<string> PendingMigrations { get; set; } = new();
}
