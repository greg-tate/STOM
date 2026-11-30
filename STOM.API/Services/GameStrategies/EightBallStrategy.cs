namespace STOM.API.Services.GameStrategies;

public class EightBallStrategy : IGameStrategy
{
    private const int BallsPerPlayer = 7;

    public (bool IsValid, string ErrorMessage) ValidateScore(int value)
    {
        if (value < 0 || value > 15)
            return (false, "Ball count must be between 0 and 15");

        return (true, string.Empty);
    }

    public (int? WinnerId, string WinReason) CalculateWinner(List<(int PlayerId, int Score)> playerScores)
    {
        var completed = playerScores.FirstOrDefault(ps => ps.Score == 8);
        if (completed.PlayerId != 0)
            return (completed.PlayerId, "Sank all balls and black 8");

        return (null, "Game in progress");
    }

    public Dictionary<string, object> GetStats(List<(int PlayerId, int Score)> playerScores)
    {
        return new Dictionary<string, object>
        {
            { "GameType", "8 Ball" },
            { "BallsPerPlayer", BallsPerPlayer },
            { "TotalBallsSunk", playerScores.Sum(ps => ps.Score) },
            { "RemainingBalls", (15 - playerScores.Sum(ps => ps.Score)) }
        };
    }

    public string FormatScoreDisplay(int score)
    {
        return $"{score}/7 balls sunk";
    }

    public string GetRulesDescription()
    {
        return @"8 Ball:
- Each player has 7 colored balls (solids or stripes)
- Black ball (8) is sunk last
- Goal: Sink all 7 assigned balls, then sink the black 8
- Winner: First player to legally sink 8 ball after their set";
    }
}
