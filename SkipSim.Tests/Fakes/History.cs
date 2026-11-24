using SkipSim.Core;

namespace SkipSim.Tests.Fakes;

internal static class History
{
    /// <summary>Each day every subject has the same outcome.</summary>
    public static IReadOnlyStudentHistory Uniform(params LessonResult[] days) =>
        Of(days.Select(day => Enumerable.Repeat(day, Subjects.Count).ToArray()).ToArray());

    /// <summary>One subject follows <paramref name="days" />, every other subject gets <paramref name="others" /> each day.</summary>
    public static IReadOnlyStudentHistory ForSubject(Subject subject, LessonResult others, params LessonResult[] days) =>
        Of(days.Select(day => Subjects.All.Select(s => s == subject ? day : others).ToArray()).ToArray());

    public static IReadOnlyStudentHistory Of(params LessonResult[][] days) => new StudentHistory(days);
}
