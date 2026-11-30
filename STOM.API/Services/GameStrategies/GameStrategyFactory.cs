namespace STOM.API.Services.GameStrategies;

public class GameStrategyFactory
{
    private static readonly Dictionary<string, IGameStrategy> Strategies = new()
    {
        { "Darts", new DartsStrategy() },
        { "8Ball", new EightBallStrategy() },
        { "Tennis", new TennisStrategy() },
        { "Cricket", new CricketStrategy() },
        { "AFL", new AFLStrategy() }
    };

    public static IGameStrategy GetStrategy(string gameTypeName)
    {
        if (Strategies.TryGetValue(gameTypeName, out var strategy))
            return strategy;

        throw new ArgumentException($"Unknown game type: {gameTypeName}", nameof(gameTypeName));
    }

    public static bool IsGameTypeSupported(string gameTypeName) =>
        Strategies.ContainsKey(gameTypeName);

    public static IEnumerable<string> GetSupportedGameTypes() =>
        Strategies.Keys;
}
