using SkipSim.Core;
using SkipSim.Tests.Fakes;

namespace SkipSim.Tests;

public class SemesterTests
{
    private static readonly TeacherRule[] AllRandom50 = Rules.Same(new TeacherRule(TeacherRuleType.Random50));

    [Theory]
    [InlineData(true, true, true, false, 1)]   // attended, asked: the student finds out, only the pirozhok
    [InlineData(true, false, false, false, 1)] // attended, not asked
    [InlineData(false, false, null, false, 7)] // skipped, not asked: +1 per skip, plus the pirozhok
    [InlineData(false, true, null, true, 0)]   // skipped, asked: caught, everything is lost
    public void AttendanceAndAsking_GiveTheRightOutcome(
        bool attended, bool asked, bool? expectedWasAsked, bool expectedCaught, int expectedPleasure)
    {
        var semester = NewSemester(
            new ScriptedStrategy(Decisions.All(attended)),
            ScriptedRandomSource.Asks(Enumerable.Repeat(asked, Subjects.Count)));

        var day = semester.PlayDay();

        Assert.All(day.Lessons, lesson => Assert.Equal(new LessonResult(attended, expectedWasAsked, expectedCaught), lesson));
        Assert.Equal(expectedPleasure, day.TotalPleasure);
        Assert.Equal(expectedPleasure, semester.TotalPleasure);
        Assert.Equal(expectedCaught, semester.Expelled);
        Assert.Equal(expectedCaught, semester.IsOver);
    }

    [Fact]
    public void Pleasure_AccumulatesOverDays()
    {
        var strategy = new ScriptedStrategy(Decisions.SkipOnly(Subject.Calculus, Subject.English));
        var semester = new Semester(strategy, new Teachers(Rules.NeverAsk(), new ScriptedRandomSource()));

        semester.PlayDay();
        semester.PlayDay();

        Assert.Equal(6, semester.TotalPleasure); // (2 skips + pirozhok) * 2 days
        Assert.Equal(3.0, semester.AveragePleasurePerDay);
    }

    [Fact]
    public void GettingCaught_WipesAllPleasureAndStopsTheSemester()
    {
        var strategy = new ScriptedStrategy(
            Decisions.All(attend: false),         // day 1: skip everything, nobody asks: +7
            Decisions.All(attend: true),          // day 2: attend everything: +1
            Decisions.SkipOnly(Subject.Physics)); // day 3: skip Physics and get asked
        bool[] asks = [.. Quiet(), .. Quiet(), .. AskOnly(Subject.Physics)];
        var semester = NewSemester(strategy, ScriptedRandomSource.Asks(asks));

        semester.PlayDay();
        semester.PlayDay();
        Assert.Equal(8, semester.TotalPleasure);

        var lastDay = semester.PlayDay();

        Assert.True(lastDay.Lessons[(int)Subject.Physics].Caught);
        Assert.Equal(0, lastDay.TotalPleasure);
        Assert.Equal(0, semester.TotalPleasure);
        Assert.True(semester.Expelled);
        Assert.True(semester.IsOver);
        Assert.Equal(3, semester.DaysPlayed);
    }

    [Fact]
    public void AfterExpulsion_NoFurtherDaysAreProcessed()
    {
        var strategy = new ScriptedStrategy(Decisions.All(attend: false));
        var semester = NewSemester(strategy, ScriptedRandomSource.Asks(AskOnly(Subject.English)));
        semester.PlayDay();

        Assert.Throws<InvalidOperationException>(() => semester.PlayDay());
        Assert.Equal(1, strategy.Calls);
        Assert.Equal(1, semester.DaysPlayed);
        Assert.Equal(0, semester.TotalPleasure);
    }

    [Fact]
    public void SemesterEndsAfterAllDays()
    {
        var semester = new Semester(
            new ScriptedStrategy(Decisions.All(attend: true)),
            new Teachers(Rules.NeverAsk(), new ScriptedRandomSource()));

        for (var day = 0; day < Semester.DefaultDays; day++)
            semester.PlayDay();

        Assert.True(semester.IsOver);
        Assert.False(semester.Expelled);
        Assert.Equal(Semester.DefaultDays, semester.TotalPleasure);
        Assert.Throws<InvalidOperationException>(() => semester.PlayDay());
    }

    [Fact]
    public void Strategy_SeesPreviousDaysButNotToday()
    {
        var observed = new List<(bool? WasAskedYesterday, bool AttendedToday)>();
        var strategy = new ScriptedStrategy(Decisions.All(attend: true))
        {
            OnDecide = (day, history) => observed.Add(
                (history.WasAsked(day - 1, Subject.Calculus), history.Attended(day, Subject.Calculus)))
        };
        var semester = NewSemester(strategy, ScriptedRandomSource.Asks([.. AskOnly(Subject.Calculus), .. Quiet()]));

        semester.PlayDay();
        semester.PlayDay();

        // Day 1: nothing before it, today unknown. Day 2: Calculus was asked on day 1, today still unknown.
        Assert.Equal(new List<(bool?, bool)> { (null, false), (true, false) }, observed);
    }

    [Fact]
    public void StrategyReturningWrongNumberOfDecisions_IsRejected()
    {
        var semester = NewSemester(new ScriptedStrategy([true, true]), new ScriptedRandomSource());

        Assert.Throws<InvalidOperationException>(() => semester.PlayDay());
    }

    private static Semester NewSemester(ScriptedStrategy strategy, IRandomSource random) =>
        new(strategy, new Teachers(AllRandom50, random));

    private static bool[] Quiet() => new bool[Subjects.Count];

    private static bool[] AskOnly(Subject subject) => Subjects.All.Select(s => s == subject).ToArray();
}
