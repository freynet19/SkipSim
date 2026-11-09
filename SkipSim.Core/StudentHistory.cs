namespace SkipSim.Core;

/// <summary>
///     Read-only view of the engine's day-by-day history that implements the public
///     IReadOnlyStudentHistory contract, so strategies never see the internal LessonResult[][] layout.
///     Days that haven't been played yet (or negative days) carry no information: not attended, WasAsked null.
/// </summary>
public sealed class StudentHistory : IReadOnlyStudentHistory
{
    private readonly IReadOnlyList<LessonResult[]> _days;

    public StudentHistory(IReadOnlyList<LessonResult[]> days) => _days = days;

    public bool Attended(int day, Subject subject) => IsPlayed(day) && _days[day][(int)subject].Attended;

    public bool? WasAsked(int day, Subject subject) => IsPlayed(day) ? _days[day][(int)subject].WasAsked : null;

    private bool IsPlayed(int day) => day >= 0 && day < _days.Count;
}
