namespace SkipSim.Core;

/// <summary>All randomness of the simulation goes through this, so tests can script it.</summary>
public interface IRandomSource
{
    /// <summary>A number in [0, 1).</summary>
    double NextDouble();

    /// <summary>A number in [0, maxExclusive).</summary>
    int Next(int maxExclusive);
}
