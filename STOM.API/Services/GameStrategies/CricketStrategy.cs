namespace STOM.API.Services.GameStrategies;

public class CricketStrategy : IGameStrategy
{
    private const int MaxWickets = 10;

    public (bool IsValid, string ErrorMessage) ValidateScore(int value)
    {
        if (value < 0)
            return (false, "Runs cannot be negative");
        if (value > 1000)
            return (false, "Runs score exceeds reasonable bounds");

        return (true, string.Empty);
    }

    public (int? WinnerId, string WinReason) CalculateWinner(List<(int PlayerId, int Score)> playerScores)
    {
        // Need innings tracking, wickets tracking
        return (null, "Match in progress");
    }

    public Dictionary<string, object> GetStats(List<(int PlayerId, int Score)> playerScores)
    {
        return new Dictionary<string, object>
        {
            { "GameType", "Cricket" },
            { "Format", "Runs/Wickets" },
            { "TotalRuns", playerScores.Sum(ps => ps.Score) },
            { "MaxWickets", MaxWickets }
        };
    }

    public string FormatScoreDisplay(int score)
    {
        return $"{score} runs";
    }

    public string GetRulesDescription()
    {
        return @"Cricket:
- Teams: 2 (Batting & Fielding)
- Innings: Each team gets 1 or 2 innings (Test/ODI/T20)
- Runs: Scored by running between wickets or hitting boundaries
- Wickets: 10 per team (team out when all batsmen out)
- Over: 6 bowls (pitches) per over
- Win: Team with most runs at end of innings";
    }
}
