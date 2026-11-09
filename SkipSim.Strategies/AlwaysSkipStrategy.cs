using SkipSim.Core;

namespace SkipSim.Strategies;

public sealed class AlwaysSkipStrategy : ISkipStrategy
{
    public string Name => "AlwaysSkip";

    public bool[] DecideDay(int day, IReadOnlyStudentHistory history)
    {
        return new bool[Subjects.Count];
    }
}