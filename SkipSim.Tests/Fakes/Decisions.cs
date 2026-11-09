using SkipSim.Core;

namespace SkipSim.Tests.Fakes;

internal static class Decisions
{
    public static bool[] All(bool attend) => Enumerable.Repeat(attend, Subjects.Count).ToArray();

    public static bool[] SkipOnly(params Subject[] skipped) =>
        Subjects.All.Select(subject => !skipped.Contains(subject)).ToArray();
}
