namespace SkipSim.Core;

/// <summary>
///     Outcome of one lesson for the student. WasAsked is null when the student skipped the lesson
///     (so they never found out); Caught means they skipped and the teacher asked anyway.
/// </summary>
public sealed record LessonResult(bool Attended, bool? WasAsked, bool Caught);
