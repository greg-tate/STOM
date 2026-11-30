namespace STOM.API.Services.GameStrategies;

public interface IGameStrategy
{
    /// <summary>Validates if a score input is valid for this game type</summary>
    (bool IsValid, string ErrorMessage) ValidateScore(int value);

    /// <summary>Calculates which player (if any) has won based on scores</summary>
    (int? WinnerId, string WinReason) CalculateWinner(List<(int PlayerId, int Score)> playerScores);

    /// <summary>Gets game-specific statistics</summary>
    Dictionary<string, object> GetStats(List<(int PlayerId, int Score)> playerScores);

    /// <summary>Formats score for UI display</summary>
    string FormatScoreDisplay(int score);

    /// <summary>Gets game-specific rules description</summary>
    string GetRulesDescription();
}
