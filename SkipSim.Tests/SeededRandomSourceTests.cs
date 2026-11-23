using SkipSim.Core;

namespace SkipSim.Tests;

public class SeededRandomSourceTests
{
    [Fact]
    public void SameState_GivesTheSameSequence()
    {
        var first = new SeededRandomSource(42);
        var second = new SeededRandomSource(42);

        for (var i = 0; i < 100; i++)
            Assert.Equal(first.NextDouble(), second.NextDouble());
    }

    [Fact]
    public void RestoringTheState_ContinuesTheSequence()
    {
        var original = new SeededRandomSource(7);
        for (var i = 0; i < 10; i++)
            original.NextDouble();

        var restored = new SeededRandomSource(original.State);

        for (var i = 0; i < 100; i++)
            Assert.Equal(original.Next(1000), restored.Next(1000));
    }

    [Fact]
    public void Numbers_StayInRange()
    {
        var random = new SeededRandomSource(1);

        for (var i = 0; i < 10_000; i++)
        {
            Assert.InRange(random.NextDouble(), 0.0, 0.9999999999999999);
            Assert.InRange(random.Next(6), 0, 5);
        }
    }
}
