using SkipSim.Core;

namespace SkipSim.Strategies;

/// <summary>All available strategies by their command-line name.</summary>
public static class StrategyCatalog
{
    private static readonly Dictionary<string, Func<ISkipStrategy>> Factories = new(StringComparer.OrdinalIgnoreCase)
    {
        ["always-attend"] = () => new AlwaysAttendStrategy(),
        ["always-skip"] = () => new AlwaysSkipStrategy(),
        ["quiet-streak"] = () => new QuietStreakStrategy()
    };

    public static IEnumerable<string> Names => Factories.Keys;

    public static ISkipStrategy? Create(string? name) =>
        name is not null && Factories.TryGetValue(name, out var create) ? create() : null;
}
