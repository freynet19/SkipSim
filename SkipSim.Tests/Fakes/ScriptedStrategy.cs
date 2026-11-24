using SkipSim.Core;

namespace SkipSim.Tests.Fakes;

/// <summary>Returns the scripted decisions for each day (the last one repeats) and counts its calls.</summary>
internal sealed class ScriptedStrategy(params bool[][] decisionsByDay) : ISkipStrategy
{
    public int Calls { get; private set; }

    public Action<int, IReadOnlyStudentHistory>? OnDecide { get; init; }

    public string Name => "Scripted";

    public bool[] DecideDay(int day, IReadOnlyStudentHistory history)
    {
        Calls++;
        OnDecide?.Invoke(day, history);
        return decisionsByDay[Math.Min(day, decisionsByDay.Length - 1)];
    }
}
