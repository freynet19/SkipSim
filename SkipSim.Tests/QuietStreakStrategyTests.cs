using SkipSim.Core;
using SkipSim.Strategies;
using SkipSim.Tests.Fakes;

namespace SkipSim.Tests;

public class QuietStreakStrategyTests
{
    private readonly QuietStreakStrategy _strategy = new(quietDays: 3);

    public static TheoryData<Subject> AllSubjects => new(Subjects.All);

    [Fact]
    public void EmptyHistory_AttendsEverything()
    {
        Assert.Equal(Decisions.All(attend: true), _strategy.DecideDay(0, History.Of()));
    }

    [Fact]
    public void QuietForFewerDaysThanTheStreak_StillAttends()
    {
        var history = History.Uniform(Lessons.Quiet, Lessons.Quiet);

        Assert.Equal(Decisions.All(attend: true), _strategy.DecideDay(2, history));
    }

    [Fact]
    public void StablyNotAsked_Skips()
    {
        var history = History.Uniform(Lessons.Quiet, Lessons.Quiet, Lessons.Quiet);

        Assert.Equal(Decisions.All(attend: false), _strategy.DecideDay(3, history));
    }

    [Fact]
    public void StablyAsked_Attends()
    {
        var history = History.Uniform(Lessons.Asked, Lessons.Asked, Lessons.Asked);

        Assert.Equal(Decisions.All(attend: true), _strategy.DecideDay(3, history));
    }

    [Theory]
    [InlineData(new[] { true, false, false })]
    [InlineData(new[] { false, true, false })]
    [InlineData(new[] { false, false, true })]
    public void MixedHistory_AnyRecentAsk_Attends(bool[] askedByDay)
    {
        var history = History.Uniform(askedByDay.Select(asked => asked ? Lessons.Asked : Lessons.Quiet).ToArray());

        Assert.Equal(Decisions.All(attend: true), _strategy.DecideDay(3, history));
    }

    [Fact]
    public void MixedHistory_OnlyTheLastDaysCount()
    {
        var history = History.Uniform(Lessons.Asked, Lessons.Quiet, Lessons.Quiet, Lessons.Quiet);

        Assert.Equal(Decisions.All(attend: false), _strategy.DecideDay(4, history));
    }

    [Fact]
    public void SkippedDayInTheWindow_BreaksTheStreak()
    {
        var history = History.Uniform(Lessons.Quiet, Lessons.Quiet, Lessons.Quiet, Lessons.Skipped, Lessons.Quiet);

        Assert.Equal(Decisions.All(attend: true), _strategy.DecideDay(5, history));
    }

    [Fact]
    public void SameHistoryAndDay_GiveTheSameDecision()
    {
        var history = History.ForSubject(Subject.Physics, Lessons.Asked, Lessons.Quiet, Lessons.Quiet, Lessons.Quiet);

        var first = _strategy.DecideDay(3, history);
        var second = _strategy.DecideDay(3, history);
        var fromAnotherInstance = new QuietStreakStrategy(quietDays: 3).DecideDay(3, history);

        Assert.Equal(first, second);
        Assert.Equal(first, fromAnotherInstance);
    }

    [Theory]
    [MemberData(nameof(AllSubjects))]
    public void EachSubjectIsDecidedOnItsOwnHistory(Subject quietSubject)
    {
        var history = History.ForSubject(quietSubject, Lessons.Asked, Lessons.Quiet, Lessons.Quiet, Lessons.Quiet);

        Assert.Equal(Decisions.SkipOnly(quietSubject), _strategy.DecideDay(3, history));
    }

    [Theory]
    [MemberData(nameof(AllSubjects))]
    public void OtherSubjectsHistory_DoesNotChangeTheDecision(Subject subject)
    {
        var othersAsked = History.ForSubject(subject, Lessons.Asked, Lessons.Quiet, Lessons.Quiet, Lessons.Quiet);
        var othersSkipped = History.ForSubject(subject, Lessons.Skipped, Lessons.Quiet, Lessons.Quiet, Lessons.Quiet);
        var othersQuiet = History.ForSubject(subject, Lessons.Quiet, Lessons.Quiet, Lessons.Quiet, Lessons.Quiet);

        var index = (int)subject;
        Assert.False(_strategy.DecideDay(3, othersAsked)[index]);
        Assert.False(_strategy.DecideDay(3, othersSkipped)[index]);
        Assert.False(_strategy.DecideDay(3, othersQuiet)[index]);
    }

    [Fact]
    public void StreakLength_IsConfigurable()
    {
        var history = History.Uniform(Lessons.Quiet);

        Assert.Equal(Decisions.All(attend: false), new QuietStreakStrategy(quietDays: 1).DecideDay(1, history));
        Assert.Equal(Decisions.All(attend: true), new QuietStreakStrategy(quietDays: 2).DecideDay(1, history));
    }

    [Fact]
    public void StreakLength_MustBePositive()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new QuietStreakStrategy(quietDays: 0));
    }
}
