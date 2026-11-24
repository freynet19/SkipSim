namespace SkipSim.Core;

public static class Subjects
{
    public static readonly IReadOnlyList<Subject> All = Enum.GetValues<Subject>();

    public static int Count => All.Count;
}
