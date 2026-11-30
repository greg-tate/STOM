using System.Text.Json.Serialization;

namespace STOM.API.Models;

public class Game
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int GameTypeId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int? CompetitionId { get; set; }
    public int? TournamentId { get; set; }
    public string Status { get; set; } = "In Progress"; // In Progress, Completed, Abandoned
    
    [JsonIgnore]
    public GameType? GameType { get; set; }
    
    public List<Score> Scores { get; set; } = new();
}
