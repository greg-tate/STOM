namespace STOM.API.Models;

public class GameType
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ScoringFormat { get; set; } = string.Empty; // Numeric, Sets, Runs, Points, etc.
    public string RulesJson { get; set; } = string.Empty; // JSON config for game-specific rules
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<Game> Games { get; set; } = new();
}
