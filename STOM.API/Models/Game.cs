namespace STOM.API.Models;

public class Game
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int? CompetitionId { get; set; }
    public int? TournamentId { get; set; }
    public List<Score> Scores { get; set; } = new();
}
