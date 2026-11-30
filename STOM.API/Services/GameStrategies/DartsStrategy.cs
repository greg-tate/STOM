namespace STOM.API.Services.GameStrategies;

public class DartsStrategy : IGameStrategy
{
    private const int StartScore = 501;

    public (bool IsValid, string ErrorMessage) ValidateScore(int value)
    {
        if (value < 0)
            return (false, "Score cannot be negative");
        if (value > 180)
            return (false, "Maximum dart score is 180 (3x triple 20)");
        if (value == 0)
            return (false, "Minimum dart score is 1");

        return (true, string.Empty);
    }

    public (int? WinnerId, string WinReason) CalculateWinner(List<(int PlayerId, int Score)> playerScores)
    {
        // In a real implementation, we'd track cumulative throws
        // For now, this is a placeholder - actual logic would need game state
        return (null, "Game in progress");
    }

    public Dictionary<string, object> GetStats(List<(int PlayerId, int Score)> playerScores)
    {
        return new Dictionary<string, object>
        {
            { "GameType", "Darts" },
            { "Format", "501" },
            { "TotalThrows", playerScores.Sum(ps => ps.Score) },
            { "AveragePerThrow", playerScores.Count > 0 ? playerScores.Average(ps => ps.Score) : 0 },
            { "MaxThrow", playerScores.Count > 0 ? playerScores.Max(ps => ps.Score) : 0 }
        };
    }

    public string FormatScoreDisplay(int score)
    {
        int remaining = StartScore - score;
        return remaining >= 0 ? remaining.ToString() : $"Bust ({Math.Abs(remaining)})";
    }

    public string GetRulesDescription()
    {
        return @"Darts (501):
- Start: 501 points
- Goal: Reach exactly 0
- Throw: Valid throws deduct from total (max 180 per turn)
- Final: Last throw must be a double
- Bust: If total goes below 0 or final isn't double, turn ends (no points deducted)
- Winner: First player to reach 0 with valid final double";
    }
}
