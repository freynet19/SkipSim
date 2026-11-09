using SkipSim.Core;

namespace SkipSim.Tests.Fakes;

internal static class Lessons
{
    public static readonly LessonResult Quiet = new(Attended: true, WasAsked: false, Caught: false);
    public static readonly LessonResult Asked = new(Attended: true, WasAsked: true, Caught: false);
    public static readonly LessonResult Skipped = new(Attended: false, WasAsked: null, Caught: false);
}
