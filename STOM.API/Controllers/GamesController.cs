using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using STOM.API.Data;
using STOM.API.Models;
using STOM.API.Services;
using STOM.API.Services.GameStrategies;

namespace STOM.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "ScorerPolicy")]
public class GamesController : ControllerBase
{
    private readonly StomDbContext _context;
    private readonly AuditService _auditService;
    private readonly ILogger<GamesController> _logger;

    public GamesController(StomDbContext context, AuditService auditService, ILogger<GamesController> logger)
    {
        _context = context;
        _auditService = auditService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<List<Game>>> GetAllGames()
    {
        try
        {
            var games = await _context.Games.Include(g => g.Scores).ToListAsync();
            _logger.LogInformation("Retrieved {GameCount} games", games.Count);
            await _auditService.LogAsync("GET_ALL_GAMES", null, "System", $"Retrieved {games.Count} games");
            return games;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving all games");
            await _auditService.LogAsync("GET_ALL_GAMES_ERROR", null, "System", $"Error retrieving games: {ex.Message}");
            throw;
        }
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Game>> GetGame(int id)
    {
        try
        {
            var game = await _context.Games
                .Include(g => g.Scores)
                .FirstOrDefaultAsync(g => g.Id == id);

            if (game == null)
            {
                _logger.LogWarning("Game {GameId} not found", id);
                await _auditService.LogAsync("GET_GAME_NOT_FOUND", id, "System", $"Game {id} not found");
                return NotFound();
            }

            _logger.LogInformation("Retrieved game {GameId}", id);
            await _auditService.LogAsync("GET_GAME", id, "System", $"Retrieved game {id}");
            return Ok(game);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving game {GameId}", id);
            await _auditService.LogAsync("GET_GAME_ERROR", id, "System", $"Error retrieving game {id}: {ex.Message}");
            throw;
        }
    }

    [HttpPost("{id}/scores")]
    public async Task<ActionResult<Score>> AddScore(int id, AddScoreRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var game = await _context.Games.FindAsync(id);
            if (game == null)
            {
                _logger.LogWarning("Cannot add score: Game {GameId} not found", id);
                await _auditService.LogAsync("ADD_SCORE_GAME_NOT_FOUND", id, "Scorer", $"Game {id} not found");
                return NotFound("Game not found");
            }

            var score = new Score { GameId = id, Value = request.Value, CreatedAt = DateTime.UtcNow };
            _context.Scores.Add(score);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Added score {ScoreId} with value {ScoreValue} to game {GameId}", score.Id, request.Value, id);
            await _auditService.LogAsync("SCORE_ADDED", score.Id, "Scorer", $"Score {request.Value} added to game {id}");

            return CreatedAtAction(nameof(GetGame), new { id = score.Id }, score);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding score to game {GameId}", id);
            await _auditService.LogAsync("ADD_SCORE_ERROR", id, "Scorer", $"Error adding score to game {id}: {ex.Message}");
            throw;
        }
    }

    [HttpPost("create")]
    public async Task<ActionResult<GameDetailsResponse>> CreateGame(CreateGameRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var gameType = await _context.GameTypes.FindAsync(request.GameTypeId);
            if (gameType == null)
            {
                _logger.LogWarning("Cannot create game: GameType {GameTypeId} not found", request.GameTypeId);
                return BadRequest("Invalid GameType ID");
            }

            var game = new Game
            {
                Name = request.Name,
                GameTypeId = request.GameTypeId,
                TournamentId = request.TournamentId,
                CompetitionId = request.CompetitionId,
                Status = "In Progress",
                CreatedAt = DateTime.UtcNow
            };

            _context.Games.Add(game);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Created game {GameId} of type {GameType}", game.Id, gameType.Name);
            await _auditService.LogAsync("GAME_CREATED", game.Id, "Admin", $"Created game: {request.Name} ({gameType.Name})");

            return CreatedAtAction(nameof(GetGame), new { id = game.Id }, MapToResponse(game, gameType));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating game");
            await _auditService.LogAsync("GAME_CREATE_ERROR", null, "System", $"Error creating game: {ex.Message}");
            throw;
        }
    }

    [HttpGet("{id}/details")]
    public async Task<ActionResult<GameDetailsResponse>> GetGameDetails(int id)
    {
        try
        {
            var game = await _context.Games
                .Include(g => g.Scores)
                .Include(g => g.GameType)
                .FirstOrDefaultAsync(g => g.Id == id);

            if (game == null)
            {
                _logger.LogWarning("Game {GameId} not found", id);
                return NotFound();
            }

            if (game.GameType == null)
            {
                _logger.LogWarning("Game {GameId} has no associated GameType", id);
                return BadRequest("Game type not found");
            }

            var response = MapToResponse(game, game.GameType);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving game details {GameId}", id);
            throw;
        }
    }

    [HttpGet("types")]
    [AllowAnonymous]
    public async Task<ActionResult<List<GameType>>> GetGameTypes()
    {
        try
        {
            var types = await _context.GameTypes.ToListAsync();
            return Ok(types);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving game types");
            throw;
        }
    }

    [HttpGet("types/{gameTypeName}/rules")]
    [AllowAnonymous]
    public ActionResult<string> GetGameRules(string gameTypeName)
    {
        try
        {
            if (!GameStrategyFactory.IsGameTypeSupported(gameTypeName))
                return BadRequest($"Game type '{gameTypeName}' not supported");

            var strategy = GameStrategyFactory.GetStrategy(gameTypeName);
            var rules = strategy.GetRulesDescription();

            return Ok(new { GameType = gameTypeName, Rules = rules });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving rules for game type {GameType}", gameTypeName);
            throw;
        }
    }

    [HttpPost("{id}/scores/validate")]
    public ActionResult<object> ValidateScore(int id, [FromQuery] int value, [FromQuery] string gameTypeName)
    {
        try
        {
            if (!GameStrategyFactory.IsGameTypeSupported(gameTypeName))
                return BadRequest($"Game type '{gameTypeName}' not supported");

            var strategy = GameStrategyFactory.GetStrategy(gameTypeName);
            var (isValid, errorMessage) = strategy.ValidateScore(value);

            return Ok(new { IsValid = isValid, ErrorMessage = errorMessage, Value = value });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating score for game {GameId}", id);
            throw;
        }
    }

    private GameDetailsResponse MapToResponse(Game game, GameType gameType)
    {
        try
        {
            var strategy = GameStrategyFactory.GetStrategy(gameType.Name);
            var playerScores = game.Scores
                .GroupBy(s => s.GameId)
                .SelectMany(g => g.Select(s => (PlayerId: s.Id, Score: s.Value)))
                .ToList();

            return new GameDetailsResponse
            {
                Id = game.Id,
                Name = game.Name,
                GameTypeId = game.GameTypeId,
                GameTypeName = gameType.Name,
                Status = game.Status,
                CreatedAt = game.CreatedAt,
                Scores = game.Scores,
                GameStats = strategy.GetStats(playerScores)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error mapping game to response");
            throw;
        }
    }
}
