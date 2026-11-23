namespace SkipSim.Core;

/// <summary>
///     Deterministic random source (the SplitMix64 algorithm) whose whole state is a single number.
///     Unlike System.Random, that state can be read and restored, so a saved semester continues
///     with exactly the random sequence it would have had without the pause.
/// </summary>
public sealed class SeededRandomSource : IRandomSource
{
    public SeededRandomSource(ulong state) => State = state;

    public SeededRandomSource() : this((ulong)Random.Shared.NextInt64())
    {
    }

    public ulong State { get; private set; }

    public double NextDouble() => (NextUInt64() >> 11) * (1.0 / (1UL << 53)); // top 53 bits → [0, 1)

    public int Next(int maxExclusive)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxExclusive);
        return (int)(NextDouble() * maxExclusive);
    }

    private ulong NextUInt64()
    {
        var z = State += 0x9E3779B97F4A7C15;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EB;
        return z ^ (z >> 31);
    }
}
