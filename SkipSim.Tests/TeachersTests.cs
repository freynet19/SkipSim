using SkipSim.Core;
using SkipSim.Tests.Fakes;

namespace SkipSim.Tests;

public class TeachersTests
{
    [Fact]
    public void FirstDay_NobodyCountsAsAskedYesterday()
    {
        // ConditionalA repeats yesterday as is, so any subject counted as "asked yesterday" would show up.
        var rules = Subjects.All
            .Select(subject => new TeacherRule(TeacherRuleType.ConditionalA, NextSubject(subject)))
            .ToArray();
        var teachers = new Teachers(rules, new ScriptedRandomSource());

        Assert.All(teachers.AskToday(), Assert.False);
    }

    [Fact]
    public void ConditionalA_FollowsSubjectAWithADayDelay()
    {
        // Calculus asks by a coin flip, everyone else asks if Calculus was asked yesterday.
        var calculusAsks = new[] { true, false, true, true };
        var rules = Subjects.All
            .Select(subject => subject == Subject.Calculus
                ? new TeacherRule(TeacherRuleType.Random50)
                : new TeacherRule(TeacherRuleType.ConditionalA, Subject.Calculus))
            .ToArray();
        var teachers = new Teachers(rules, ScriptedRandomSource.Asks(calculusAsks));

        var physicsAsks = calculusAsks.Select(_ => teachers.AskToday()[(int)Subject.Physics]).ToArray();

        Assert.Equal(new[] { false, true, false, true }, physicsAsks);
    }

    [Fact]
    public void XorAB_FollowsYesterdaysAAndB()
    {
        // Calculus (A) and LinearAlgebra (B) flip coins, everyone else asks if exactly one of them was asked.
        bool[][] coinsByDay = [[true, false], [true, true], [false, false], [false, true], [false, false]];
        var rules = Subjects.All
            .Select(subject => subject is Subject.Calculus or Subject.LinearAlgebra
                ? new TeacherRule(TeacherRuleType.Random50)
                : new TeacherRule(TeacherRuleType.XorAB, Subject.Calculus, Subject.LinearAlgebra))
            .ToArray();
        var teachers = new Teachers(rules, ScriptedRandomSource.Asks(coinsByDay.SelectMany(day => day)));

        var physicsAsks = coinsByDay.Select(_ => teachers.AskToday()[(int)Subject.Physics]).ToArray();

        Assert.Equal(new[] { false, true, false, false, true }, physicsAsks);
    }

    [Fact]
    public void ConditionalA_OnOwnSubject_NeverAsks()
    {
        var teachers = new Teachers(Rules.NeverAsk(), new ScriptedRandomSource());

        for (var day = 0; day < 10; day++)
            Assert.All(teachers.AskToday(), Assert.False);
    }

    private static Subject NextSubject(Subject subject) => (Subject)(((int)subject + 1) % Subjects.Count);
}
