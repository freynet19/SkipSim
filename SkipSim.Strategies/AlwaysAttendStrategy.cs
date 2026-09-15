using SkipSim.Core;

namespace SkipSim.Strategies;

public class AlwaysAttendStrategy : ISkipStrategy
{
    public string Name => "AlwaysAttend";

    public bool[] DecideDay(int day, IReadOnlyStudentHistory history)
    {
        var decisions = new bool[Enum.GetValues<Subject>().Length];
        Array.Fill(decisions, true);
        return decisions;
    }
}