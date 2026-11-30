namespace STOM.API.Services.GameStrategies;

public class TennisStrategy : IGameStrategy
{
    private const int PointsPerGame = 4;

    public (bool IsValid, string ErrorMessage) ValidateScore(int value)
    {
        if (value < 0 || value > 100)
            return (false, "Points must be between 0 and 100");

        return (true, string.Empty);
    }

    public (int? WinnerId, string WinReason) CalculateWinner(List<(int PlayerId, int Score)> playerScores)
    {
        // Win is typically best of 3 sets, need full match tracking
        return (null, "Match in progress");
    }

    public Dictionary<string, object> GetStats(List<(int PlayerId, int Score)> playerScores)
    {
        return new Dictionary<string, object>
        {
            { "GameType", "Tennis" },
            { "Format", "Points/Games/Sets" },
            { "TotalPointsPlayed", playerScores.Sum(ps => ps.Score) },
            { "PointsPerGame", PointsPerGame }
        };
    }

    public string FormatScoreDisplay(int score)
    {
        return score switch
        {
            0 => "0 (Love)",
            1 => "15",
            2 => "30",
            3 => "40",
            _ => score.ToString()
        };
    }

    public string GetRulesDescription()
    {
        return @"Tennis:
- Points: 0, 15, 30, 40, Deuce, Advantage, Win
- Game: First to 4 points with 2-point lead
- Set: First to 6 games with 2-game lead (or 7-6 tiebreak)
- Match: Typically Best of 3 sets
- Scoring: Love (0), 15, 30, 40, Deuce, Advantage";
    }
}
