using SkipSim.Core;

namespace SkipSim.Strategies;

public sealed class AlwaysAttendStrategy : ISkipStrategy
{
    public string Name => "AlwaysAttend";

    public bool[] DecideDay(int day, IReadOnlyStudentHistory history)
    {
        var decisions = new bool[Subjects.Count];
        Array.Fill(decisions, true);
        return decisions;
    }
}