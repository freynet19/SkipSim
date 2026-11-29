using SkipSim.Core;

namespace SkipSim.Contracts;

/// <summary>HTTP routes shared by the services that serve them and the clients that call them.</summary>
public static class Routes
{
    public const string LessonTemplate = "/semesters/{semesterId:guid}/days/{day:int}/lesson";

    public const string AskedTemplate = "/semesters/{semesterId:guid}/days/{day:int}/subjects/{subject}";

    public static string Lesson(Guid semesterId, int day) => $"/semesters/{semesterId}/days/{day}/lesson";

    public static string Asked(Guid semesterId, int day, Subject subject) =>
        $"/semesters/{semesterId}/days/{day}/subjects/{subject}";
}
