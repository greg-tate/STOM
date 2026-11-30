using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using STOM.API.Data;
using STOM.API.Models;
using STOM.API.Services;

namespace STOM.API.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Policy = "SuperAdminPolicy")]
public class AdminController : ControllerBase
{
    private readonly StomDbContext _context;
    private readonly AuditService _auditService;
    private readonly BracketGenerator _bracketGenerator;
    private readonly PlayerImportService _playerImportService;
    private readonly ILogger<AdminController> _logger;

    public AdminController(
        StomDbContext context,
        AuditService auditService,
        BracketGenerator bracketGenerator,
        PlayerImportService playerImportService,
        ILogger<AdminController> logger)
    {
        _context = context;
        _auditService = auditService;
        _bracketGenerator = bracketGenerator;
        _playerImportService = playerImportService;
        _logger = logger;
    }

    [HttpPost("competitions/create")]
    public async Task<ActionResult<Tournament>> CreateCompetition(CompetitionRequest req)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        // Validate date is not in the past
        if (req.Date < DateTime.Now.Date)
        {
            ModelState.AddModelError(nameof(req.Date), "Competition date must be today or in the future");
            return BadRequest(ModelState);
        }

        var competition = new Tournament { Name = req.Name, Date = req.Date, Status = "Planning" };
        _context.Tournaments.Add(competition);
        await _context.SaveChangesAsync();

        var userId = User.Identity?.Name ?? "Unknown";
        await _auditService.LogAsync("Competition created", competition.Id, userId, $"Competition '{req.Name}'");

        return CreatedAtAction(nameof(CreateCompetition), competition);
    }

    [HttpPost("competitions/{id}/brackets")]
    public async Task<ActionResult<BracketGenerationResult>> GenerateBrackets(int id)
    {
        var result = await _bracketGenerator.GenerateAsync(id);

        if (result.IsSuccessful)
        {
            var userId = User.Identity?.Name ?? "Unknown";
            await _auditService.LogAsync(
                "Tournament brackets generated",
                id,
                userId,
                $"Generated {result.GeneratedGameCount} games ({result.RoundCount} rounds) for tournament '{result.TournamentName}'");

            return Ok(result);
        }
        else
        {
            return BadRequest(result);
        }
    }

    [HttpPost("players/import-bulk")]
    public async Task<ActionResult<ImportResult>> ImportPlayers(IFormFile file)
    {
        var result = await _playerImportService.ImportAsync(file);

        var userId = User.Identity?.Name ?? "Unknown";
        await _auditService.LogAsync("Bulk player import", null, userId, $"Imported {result.ImportedCount} players");

        return Ok(result);
    }

    [HttpGet("audit-logs")]
    [Authorize(Policy = "SuperAdminPolicy")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<AuditLog>>> GetAuditLogs([FromQuery] DateTime? since)
    {
        try
        {
            var userId = User.Identity?.Name ?? "Unknown";
            _logger.LogInformation("GetAuditLogs called by {User} with since={Since}", userId, since);
            
            if (!await _context.Database.CanConnectAsync())
            {
                _logger.LogError("Cannot connect to database during audit log retrieval");
                return StatusCode(StatusCodes.Status500InternalServerError, 
                    new { error = "Service temporarily unavailable" });
            }

            var query = _context.AuditLogs.AsQueryable();

            if (since.HasValue)
                query = query.Where(a => a.Timestamp >= since.Value);

            var logs = await query.OrderByDescending(a => a.Timestamp).ToListAsync();
            _logger.LogInformation("Retrieved {Count} audit logs for user {User}", logs.Count, userId);
            await _auditService.LogAsync("AUDIT_LOGS_RETRIEVED", null, userId, $"Retrieved {logs.Count} audit logs");
            
            return Ok(logs);
        }
        catch (Exception ex)
        {
            var userId = User.Identity?.Name ?? "Unknown";
            _logger.LogError(ex, "Error fetching audit logs for user {User}: {ErrorType}", userId, ex.GetType().Name);
            await _auditService.LogAsync("AUDIT_LOGS_ERROR", null, userId, $"Error retrieving audit logs: {ex.GetType().Name}");
            
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { error = "Failed to retrieve audit logs" });
        }
    }

    [HttpPost("scores/{id}/correction")]
    public async Task<ActionResult<Score>> CorrectScore(int id, AddScoreRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var score = await _context.Scores.FindAsync(id);
        if (score == null)
            return NotFound("Score not found");

        var oldValue = score.Value;
        score.Value = request.Value;
        await _context.SaveChangesAsync();

        var userId = User.Identity?.Name ?? "Unknown";
        await _auditService.LogAsync("Score corrected", id, userId, $"Changed from {oldValue} to {request.Value}");

        return Ok(score);
    }
}
