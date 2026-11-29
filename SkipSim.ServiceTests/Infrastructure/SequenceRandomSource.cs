using SkipSim.Core;

namespace SkipSim.ServiceTests.Infrastructure;

/// <summary>Returns the given numbers in order and fails loudly if asked for more than was given.</summary>
internal sealed class SequenceRandomSource(IEnumerable<double> numbers) : IRandomSource
{
    private readonly Queue<double> _numbers = new(numbers);

    /// <summary>For Random50 teachers: true = the teacher asks, false = stays quiet.</summary>
    public static SequenceRandomSource Asks(params bool[] asks) => new(asks.Select(ask => ask ? 0.0 : 0.99));

    public double NextDouble() =>
        _numbers.TryDequeue(out var number) ? number : throw new InvalidOperationException("No random number left.");

    public int Next(int maxExclusive) => throw new NotSupportedException("Teachers in these tests never draw rules.");
}
