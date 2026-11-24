namespace SkipSim.Core;

public sealed class SystemRandomSource(Random random) : IRandomSource
{
    public SystemRandomSource() : this(new Random())
    {
    }

    public double NextDouble() => random.NextDouble();

    public int Next(int maxExclusive) => random.Next(maxExclusive);
}
