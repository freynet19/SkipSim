using SkipSim.Core;

namespace SkipSim.Tests.Fakes;

internal static class Rules
{
    public static TeacherRule[] Same(TeacherRule rule) => Enumerable.Repeat(rule, Subjects.Count).ToArray();

    /// <summary>Every teacher has ConditionalA on their own subject: nobody is ever asked.</summary>
    public static TeacherRule[] NeverAsk() =>
        Subjects.All.Select(subject => new TeacherRule(TeacherRuleType.ConditionalA, subject)).ToArray();
}
