namespace SkipSim.Core;

/// <summary>
///     Outcome of one lesson for the student. WasAsked is null when the student skipped the lesson
///     (so they never found out); Caught means they skipped and the teacher asked anyway.
/// </summary>
public sealed record LessonResult(bool Attended, bool? WasAsked, bool Caught)
{
    /// <summary>Short notation: A/A attended and asked, A/- attended, S skipped, S/X caught skipping.</summary>
    public string Code => Attended
        ? (WasAsked == true ? "A/A" : "A/-")
        : (Caught ? "S/X" : "S");

    /// <summary>What the student learns from a lesson, given whether they came and whether the teacher asked.</summary>
    public static LessonResult Resolve(bool attended, bool asked) => new(
        Attended: attended,
        WasAsked: attended ? asked : null, // the student only finds out by being there
        Caught: !attended && asked);
}
