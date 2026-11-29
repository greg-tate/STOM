using Microsoft.EntityFrameworkCore;
using STOM.API.Data;
using STOM.API.Models;

namespace STOM.API.Services;

public class BracketGenerator
{
    private readonly StomDbContext _context;
    private readonly ILogger<BracketGenerator> _logger;

    public BracketGenerator(StomDbContext context, ILogger<BracketGenerator> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Generates a single-elimination bracket for a tournament.
    /// Creates Game records paired by player count, organized by rounds.
    /// </summary>
    public async Task<BracketGenerationResult> GenerateAsync(int tournamentId)
    {
        var result = new BracketGenerationResult();

        try
        {
            // Get tournament
            var tournament = await _context.Tournaments.FindAsync(tournamentId);
            if (tournament == null)
            {
                result.Errors.Add($"Tournament {tournamentId} not found");
                _logger.LogWarning("Tournament not found: {TournamentId}", tournamentId);
                return result;
            }

            // Get registered players for this tournament
            // For now, use all players (future: add tournament registrations table)
            var players = await _context.Players.ToListAsync();
            
            if (players.Count == 0)
            {
                result.Errors.Add("No players available to generate bracket");
                _logger.LogWarning("No players available for bracket generation");
                return result;
            }

            if (players.Count < 2)
            {
                result.Errors.Add("At least 2 players required to generate a bracket");
                return result;
            }

            // Check if bracket already exists for this tournament
            var existingGames = await _context.Games
                .Where(g => g.TournamentId == tournamentId)
                .CountAsync();

            if (existingGames > 0)
            {
                result.Errors.Add($"Bracket already exists for tournament {tournamentId} ({existingGames} games)");
                _logger.LogWarning("Bracket already exists for tournament {TournamentId}", tournamentId);
                return result;
            }

            // Generate single-elimination bracket
            using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                try
                {
                    var games = GenerateSingleElimination(players, tournament);
                    
                    _context.Games.AddRange(games);
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    result.GeneratedGameCount = games.Count;
                    result.TournamentId = tournamentId;
                    result.TournamentName = tournament.Name;
                    result.BracketType = "Single Elimination";
                    result.PlayerCount = players.Count;
                    result.RoundCount = CalculateRoundCount(players.Count);

                    _logger.LogInformation(
                        "Generated {GameCount} games for {RoundCount} rounds with {PlayerCount} players",
                        games.Count, result.RoundCount, players.Count);
                }
                catch (Exception)
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating bracket for tournament {TournamentId}", tournamentId);
            result.Errors.Add($"Bracket generation failed: {ex.Message}");
            return result;
        }
    }

    private List<Game> GenerateSingleElimination(List<Player> players, Tournament tournament)
    {
        var games = new List<Game>();
        var shuffledPlayers = players.OrderBy(p => Guid.NewGuid()).ToList();

        // Calculate number of byes needed to reach a power of 2
        var playerCount = shuffledPlayers.Count;
        var nextPowerOfTwo = GetNextPowerOfTwo(playerCount);
        var byeCount = nextPowerOfTwo - playerCount;

        _logger.LogDebug("Single elimination: {PlayerCount} players, {ByeCount} byes for round size {NextPowerOfTwo}",
            playerCount, byeCount, nextPowerOfTwo);

        // Round 1: Pair players, with byes as needed
        var round1Games = new List<(Player, Player?)>();
        
        for (int i = 0; i < shuffledPlayers.Count - 1; i += 2)
        {
            if (i + 1 < shuffledPlayers.Count)
            {
                round1Games.Add((shuffledPlayers[i], shuffledPlayers[i + 1]));
            }
        }

        // Add bye (single player gets advanced automatically)
        if (shuffledPlayers.Count % 2 == 1)
        {
            round1Games.Add((shuffledPlayers[^1], null)); // Last player if odd
        }

        // Create games for round 1
        int gameNumber = 1;
        foreach (var (player1, player2) in round1Games)
        {
            games.Add(new Game
            {
                Name = $"{tournament.Name} - Round 1 - Game {gameNumber}",
                TournamentId = tournament.Id,
                CreatedAt = DateTime.UtcNow
                // Note: Future enhancement would associate players with games via a GameParticipant table
            });
            gameNumber++;
        }

        // For single elimination, calculate remaining rounds
        // Each round has half the games of the previous round
        int remainingRounds = CalculateRoundCount(playerCount) - 1;
        for (int round = 2; round <= remainingRounds + 1; round++)
        {
            int gamesInRound = round1Games.Count / (int)Math.Pow(2, round - 1);
            if (gamesInRound < 1) break;

            for (int i = 0; i < gamesInRound; i++)
            {
                games.Add(new Game
                {
                    Name = $"{tournament.Name} - Round {round} - Game {i + 1}",
                    TournamentId = tournament.Id,
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        return games;
    }

    private int GetNextPowerOfTwo(int n)
    {
        if (n <= 1) return 1;
        return (int)Math.Pow(2, Math.Ceiling(Math.Log2(n)));
    }

    private int CalculateRoundCount(int playerCount)
    {
        if (playerCount <= 1) return 1;
        return (int)Math.Ceiling(Math.Log2(playerCount));
    }
}

/// <summary>
/// Result of bracket generation operation
/// </summary>
public class BracketGenerationResult
{
    public int TournamentId { get; set; }
    public string TournamentName { get; set; } = string.Empty;
    public string BracketType { get; set; } = string.Empty;
    public int GeneratedGameCount { get; set; }
    public int PlayerCount { get; set; }
    public int RoundCount { get; set; }
    public List<string> Errors { get; set; } = new();

    public bool IsSuccessful => Errors.Count == 0 && GeneratedGameCount > 0;
}
