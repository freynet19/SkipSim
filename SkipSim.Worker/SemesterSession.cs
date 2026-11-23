using SkipSim.Core;

namespace SkipSim.Worker;

/// <summary>A semester being played, together with its id in the database and its random generator.</summary>
public sealed record SemesterSession(int Id, string Strategy, Semester Semester, SeededRandomSource Random, bool Resumed)
{
    public SemesterState Capture() => SemesterState.Capture(Strategy, Semester, Random);
}
