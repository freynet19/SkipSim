using SkipSim.Core;

namespace SkipSim.Contracts;

/// <summary>
///     Teacher → Student: only what the student can know. WasAsked is null for a skipped lesson;
///     a skipping student only learns about being asked by getting caught.
/// </summary>
public sealed record LessonResponse(bool? WasAsked, bool Caught)
{
    public static LessonResponse From(LessonResult lesson) => new(lesson.WasAsked, lesson.Caught);

    public LessonResult ToLessonResult(bool attended) => new(attended, WasAsked, Caught);
}
