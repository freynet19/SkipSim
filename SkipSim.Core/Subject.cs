namespace SkipSim.Core;

public enum Subject
{
    Calculus,
    LinearAlgebra,
    DiscreteMath,
    Programming,
    Physics,
    English
}

public static class Subjects
{
    public static readonly IReadOnlyList<Subject> All = Enum.GetValues<Subject>();

    public static int Count => All.Count;
}
