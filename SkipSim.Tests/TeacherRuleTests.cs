using SkipSim.Core;
using SkipSim.Tests.Fakes;

namespace SkipSim.Tests;

public class TeacherRuleTests
{
    private static readonly IRandomSource NoRandomness = new ScriptedRandomSource();

    [Theory]
    [InlineData(0.0, true)]
    [InlineData(0.49, true)]
    [InlineData(0.5, false)]
    [InlineData(0.99, false)]
    public void Random50_AsksWhenTheRandomNumberIsBelowHalf(double randomNumber, bool expected)
    {
        var rule = new TeacherRule(TeacherRuleType.Random50);

        var asked = rule.ShouldAsk(Yesterday(), new ScriptedRandomSource(doubles: [randomNumber]));

        Assert.Equal(expected, asked);
    }

    [Fact]
    public void Random50_IgnoresYesterday()
    {
        var rule = new TeacherRule(TeacherRuleType.Random50);
        var everyoneAsked = Yesterday(Subjects.All.ToArray());

        Assert.False(rule.ShouldAsk(everyoneAsked, new ScriptedRandomSource(doubles: [0.99])));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ConditionalA_AsksExactlyWhenSubjectAWasAskedYesterday(bool aWasAsked)
    {
        var rule = new TeacherRule(TeacherRuleType.ConditionalA, Subject.Physics);
        var yesterday = aWasAsked ? Yesterday(Subject.Physics) : Yesterday();

        Assert.Equal(aWasAsked, rule.ShouldAsk(yesterday, NoRandomness));
    }

    [Fact]
    public void ConditionalA_IgnoresSubjectsOtherThanA()
    {
        var rule = new TeacherRule(TeacherRuleType.ConditionalA, Subject.Physics);
        var everyoneButAAsked = Yesterday(Subjects.All.Where(s => s != Subject.Physics).ToArray());

        Assert.False(rule.ShouldAsk(everyoneButAAsked, NoRandomness));
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    [InlineData(true, true, false)]
    public void XorAB_AsksWhenExactlyOneOfAAndBWasAskedYesterday(bool aWasAsked, bool bWasAsked, bool expected)
    {
        var rule = new TeacherRule(TeacherRuleType.XorAB, Subject.Calculus, Subject.English);
        var asked = new List<Subject>();
        if (aWasAsked) asked.Add(Subject.Calculus);
        if (bWasAsked) asked.Add(Subject.English);

        Assert.Equal(expected, rule.ShouldAsk(Yesterday(asked.ToArray()), NoRandomness));
    }

    private static bool[] Yesterday(params Subject[] asked) =>
        Subjects.All.Select(asked.Contains).ToArray();
}
