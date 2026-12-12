using SkipSim.Core;

namespace SkipSim.IntegrationTests.Infrastructure;

/// <summary>A semester in play: its id in the database plus the live objects to continue it.</summary>
internal sealed record PlayedSemester(int Id, string Strategy, Semester Semester, SeededRandomSource Random)
{
    public SemesterState Capture() => SemesterState.Capture(Strategy, Semester, Random);
}
