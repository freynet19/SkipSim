using SkipSim.Core;

namespace SkipSim.Tests.Fakes;

/// <summary>Returns pre-scripted values and fails loudly if the code asks for more than was scripted.</summary>
internal sealed class ScriptedRandomSource : IRandomSource
{
    private readonly Queue<double> _doubles;
    private readonly Queue<int> _ints;

    public ScriptedRandomSource(IEnumerable<double>? doubles = null, IEnumerable<int>? ints = null)
    {
        _doubles = new Queue<double>(doubles ?? []);
        _ints = new Queue<int>(ints ?? []);
    }

    /// <summary>Scripts Random50 teachers: true = the teacher asks, false = stays quiet, in call order.</summary>
    public static ScriptedRandomSource Asks(IEnumerable<bool> asks) =>
        new(doubles: asks.Select(ask => ask ? 0.0 : 0.99));

    public double NextDouble() =>
        _doubles.TryDequeue(out var value)
            ? value
            : throw new InvalidOperationException("No scripted NextDouble() value left.");

    public int Next(int maxExclusive)
    {
        if (!_ints.TryDequeue(out var value))
            throw new InvalidOperationException("No scripted Next() value left.");
        if (value < 0 || value >= maxExclusive)
            throw new InvalidOperationException($"Scripted value {value} is outside [0, {maxExclusive}).");
        return value;
    }
}
