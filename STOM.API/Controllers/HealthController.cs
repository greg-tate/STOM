using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using STOM.API.Data;
using STOM.API.Services;

namespace STOM.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    private readonly StomDbContext _dbContext;
    private readonly DatabaseInitializationService _dbInitService;
    private readonly AuditService _auditService;
    private readonly ILogger<HealthController> _logger;

    public HealthController(
        StomDbContext dbContext,
        DatabaseInitializationService dbInitService,
        AuditService auditService,
        ILogger<HealthController> logger)
    {
        _dbContext = dbContext;
        _dbInitService = dbInitService;
        _auditService = auditService;
        _logger = logger;
    }

    /// <summary>
    /// Liveness check endpoint - indicates if the API process is running (no authentication required).
    /// Does not check database availability.
    /// </summary>
    [HttpGet("live")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public ActionResult<HealthStatus> GetLiveness()
    {
        return Ok(new HealthStatus
        {
            Status = "Alive",
            Message = "API process is running",
            Timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Readiness check endpoint - indicates if the API and database are ready to serve requests.
    /// Returns generic status without exposing sensitive details.
    /// </summary>
    [HttpGet("ready")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<HealthStatus>> GetReadiness()
    {
        try
        {
            var isHealthy = await _dbInitService.VerifyDatabaseHealthAsync(_dbContext);
            
            if (!isHealthy)
            {
                _logger.LogWarning("Readiness check failed: Database is not available");
                await _auditService.LogAsync("READINESS_CHECK_FAILED", null, "System", "Database unavailable");
                
                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                    new HealthStatus
                    {
                        Status = "NotReady",
                        Message = "Service is not ready",
                        Timestamp = DateTime.UtcNow
                    });
            }

            _logger.LogInformation("Readiness check passed");
            await _auditService.LogAsync("READINESS_CHECK_PASSED", null, "System", "Ready to serve");
            
            return Ok(new HealthStatus
            {
                Status = "Ready",
                Message = "Service is ready",
                Timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during readiness check");
            await _auditService.LogAsync("READINESS_CHECK_ERROR", null, "System", $"Readiness check error: {ex.GetType().Name}");
            
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new HealthStatus
                {
                    Status = "Error",
                    Message = "Service is not ready",
                    Timestamp = DateTime.UtcNow
                });
        }
    }

    /// <summary>
    /// Detailed database diagnostics including migration information.
    /// Requires SuperAdmin authentication to prevent information disclosure.
    /// </summary>
    [HttpGet("database")]
    [Authorize(Policy = "SuperAdminPolicy")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<DatabaseDiagnostics>> GetDatabaseDiagnostics()
    {
        try
        {
            var dbInfo = await _dbInitService.GetDatabaseInfoAsync(_dbContext);
            
            _logger.LogInformation("Retrieved database diagnostics: {AppliedCount} applied, {PendingCount} pending migrations",
                dbInfo.AppliedMigrations.Count, dbInfo.PendingMigrations.Count);
            await _auditService.LogAsync("DATABASE_DIAGNOSTICS_RETRIEVED", null, User.Identity?.Name ?? "Unknown",
                $"Retrieved diagnostics: {dbInfo.AppliedMigrations.Count} applied migrations, {dbInfo.PendingMigrations.Count} pending");
            
            return Ok(new DatabaseDiagnostics
            {
                CanConnect = dbInfo.CanConnect,
                AppliedMigrationsCount = dbInfo.AppliedMigrations.Count,
                AppliedMigrations = dbInfo.AppliedMigrations,
                PendingMigrationsCount = dbInfo.PendingMigrations.Count,
                PendingMigrations = dbInfo.PendingMigrations,
                Timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving database diagnostics");
            await _auditService.LogAsync("DATABASE_DIAGNOSTICS_ERROR", null, User.Identity?.Name ?? "Unknown", 
                $"Failed to retrieve diagnostics: {ex.GetType().Name}");
            
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { error = "Failed to retrieve database diagnostics" });
        }
    }
}

public class HealthStatus
{
    public string Status { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}

public class DatabaseDiagnostics
{
    public bool CanConnect { get; set; }
    public int AppliedMigrationsCount { get; set; }
    public List<string> AppliedMigrations { get; set; } = new();
    public int PendingMigrationsCount { get; set; }
    public List<string> PendingMigrations { get; set; } = new();
    public DateTime Timestamp { get; set; }
}
