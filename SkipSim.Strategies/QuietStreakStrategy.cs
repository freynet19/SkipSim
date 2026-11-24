using SkipSim.Core;

namespace SkipSim.Strategies;

/// <summary>
///     Skips a subject only after its teacher stayed quiet for <see cref="QuietDays" /> days in a row
///     while the student was there; otherwise attends. Each subject is decided from its own history alone.
/// </summary>
public sealed class QuietStreakStrategy : ISkipStrategy
{
    public const int DefaultQuietDays = 3;

    public QuietStreakStrategy(int quietDays = DefaultQuietDays)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quietDays);
        QuietDays = quietDays;
    }

    public int QuietDays { get; }

    public string Name => "QuietStreak";

    public bool[] DecideDay(int day, IReadOnlyStudentHistory history) =>
        Subjects.All.Select(subject => !IsQuietStreak(day, subject, history)).ToArray();

    // A skipped day breaks the streak: nothing was learned about the teacher on that day.
    private bool IsQuietStreak(int day, Subject subject, IReadOnlyStudentHistory history) =>
        day >= QuietDays && Enumerable.Range(day - QuietDays, QuietDays)
            .All(d => history.Attended(d, subject) && history.WasAsked(d, subject) == false);
}
