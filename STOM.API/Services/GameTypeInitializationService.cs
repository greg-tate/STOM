using STOM.API.Data;
using STOM.API.Models;

namespace STOM.API.Services;

public class GameTypeInitializationService
{
    private readonly StomDbContext _context;
    private readonly ILogger<GameTypeInitializationService> _logger;

    public GameTypeInitializationService(StomDbContext context, ILogger<GameTypeInitializationService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task InitializeGameTypesAsync()
    {
        try
        {
            // Check if game types already exist
            if (_context.GameTypes.Any())
            {
                _logger.LogInformation("Game types already initialized");
                return;
            }

            var gameTypes = new[]
            {
                new GameType
                {
                    Name = "Darts",
                    ScoringFormat = "Numeric",
                    RulesJson = "{\"startScore\":501,\"winCondition\":\"reachZero\",\"maxThrow\":180,\"requireDoubleFinal\":true}"
                },
                new GameType
                {
                    Name = "8Ball",
                    ScoringFormat = "Balls",
                    RulesJson = "{\"ballsPerPlayer\":7,\"totalBalls\":15,\"requireBlack8Last\":true}"
                },
                new GameType
                {
                    Name = "Tennis",
                    ScoringFormat = "Points",
                    RulesJson = "{\"pointsPerGame\":4,\"gamesPerSet\":6,\"setsPerMatch\":3,\"requireDeuceWin\":true}"
                },
                new GameType
                {
                    Name = "Cricket",
                    ScoringFormat = "Runs",
                    RulesJson = "{\"maxWickets\":10,\"oversPerInnings\":50,\"pointsPerRun\":1}"
                },
                new GameType
                {
                    Name = "AFL",
                    ScoringFormat = "Goals",
                    RulesJson = "{\"pointsPerGoal\":6,\"pointsPerBehind\":1,\"quartersPerMatch\":4}"
                }
            };

            await _context.GameTypes.AddRangeAsync(gameTypes);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Initialized {GameTypeCount} game types", gameTypes.Length);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error initializing game types");
            throw;
        }
    }
}
