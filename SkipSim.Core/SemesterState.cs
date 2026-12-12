namespace SkipSim.Core;

/// <summary>
///     Everything needed to continue a semester exactly where it stopped: the hidden teacher rules,
///     who was asked yesterday, the random generator state, the student's history and progress.
/// </summary>
/// <param name="Strategy">Name the strategy can be recreated by when the semester is restored.</param>
public sealed record SemesterState(
    string Strategy,
    int Days,
    IReadOnlyList<TeacherRule> Rules,
    IReadOnlyList<bool> AskedYesterday,
    ulong RandomState,
    IReadOnlyList<LessonResult[]> History,
    int TotalPleasure,
    bool Expelled)
{
    /// <summary>A semester that hasn't started yet: nothing played, nobody asked "yesterday".</summary>
    /// <param name="randomState">Generator state after the rules were drawn, so play continues the same sequence.</param>
    public static SemesterState New(
        string strategy, IReadOnlyList<TeacherRule> rules, ulong randomState, int days = Semester.DefaultDays) =>
        new(strategy, days, rules.ToArray(), new bool[Subjects.Count], randomState, [], 0, false);

    /// <param name="random">The random source the semester's teachers were created with.</param>
    public static SemesterState Capture(string strategy, Semester semester, SeededRandomSource random) => new(
        strategy,
        semester.Days,
        semester.Teachers.Rules.ToArray(),
        semester.Teachers.AskedYesterday.ToArray(),
        random.State,
        semester.History.Select(day => day.ToArray()).ToArray(),
        semester.TotalPleasure,
        semester.Expelled);

    public (Semester Semester, SeededRandomSource Random) Restore(ISkipStrategy strategy)
    {
        var random = new SeededRandomSource(RandomState);
        var teachers = new Teachers(Rules, random, AskedYesterday);
        return (new Semester(strategy, teachers, Days, History, TotalPleasure, Expelled), random);
    }
}
