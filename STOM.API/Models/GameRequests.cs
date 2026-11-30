namespace STOM.API.Models;

public class CreateGameRequest
{
    public string Name { get; set; } = string.Empty;
    public int GameTypeId { get; set; }
    public int? TournamentId { get; set; }
    public int? CompetitionId { get; set; }
}

public class GameDetailsResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int GameTypeId { get; set; }
    public string GameTypeName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public List<Score> Scores { get; set; } = new();
    public Dictionary<string, object> GameStats { get; set; } = new();
}
