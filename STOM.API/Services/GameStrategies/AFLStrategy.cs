namespace STOM.API.Services.GameStrategies;

public class AFLStrategy : IGameStrategy
{
    private const int PointsPerGoal = 6;
    private const int PointsPerBehind = 1;

    public (bool IsValid, string ErrorMessage) ValidateScore(int value)
    {
        if (value < 0)
            return (false, "Score cannot be negative");
        if (value > 500)
            return (false, "Score exceeds reasonable bounds");

        return (true, string.Empty);
    }

    public (int? WinnerId, string WinReason) CalculateWinner(List<(int PlayerId, int Score)> playerScores)
    {
        if (playerScores.Count < 2)
            return (null, "Need at least 2 teams");

        var winner = playerScores.OrderByDescending(ps => ps.Score).FirstOrDefault();
        return (winner.PlayerId, $"Team scored {winner.Score} points");
    }

    public Dictionary<string, object> GetStats(List<(int PlayerId, int Score)> playerScores)
    {
        return new Dictionary<string, object>
        {
            { "GameType", "AFL (Australian Rules Football)" },
            { "Format", "Goals and Behinds" },
            { "TotalPoints", playerScores.Sum(ps => ps.Score) },
            { "PointsPerGoal", PointsPerGoal },
            { "PointsPerBehind", PointsPerBehind }
        };
    }

    public string FormatScoreDisplay(int score)
    {
        int goals = score / 6;
        int behinds = (score % 6) / 1;
        return $"{goals}.{behinds} ({score} pts)";
    }

    public string GetRulesDescription()
    {
        return @"AFL (Australian Rules Football):
- Goals: 6 points each (ball between goal posts)
- Behinds: 1 point each (ball between behind posts or kicked over goal)
- Format: G.B (Goals.Behinds) - e.g., 15.12 = 15 goals, 12 behinds = 102 points
- Quarters: 4 x 20 minutes (or 25 in finals)
- Winner: Team with most points at end of match";
    }
}
