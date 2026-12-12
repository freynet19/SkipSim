using SkipSim.Core;
using SkipSim.Strategies;

namespace SkipSim.Tests;

public class SemesterStateTests
{
    public static TheoryData<string, ulong> Runs => new()
    {
        { "always-attend", 1 },
        { "always-attend", 2 },
        { "quiet-streak", 3 },
        { "quiet-streak", 4 },
        { "quiet-streak", 5 }
    };

    [Theory]
    [MemberData(nameof(Runs))]
    public void ContinuingFromACapturedState_MatchesAnUninterruptedRun(string strategy, ulong seed)
    {
        var uninterrupted = PlayToTheEnd(Start(strategy, seed).Restore(StrategyCatalog.Create(strategy)!).Semester);

        foreach (var pauseAfter in PausePoints(uninterrupted.Count))
        {
            var (semester, random) = Start(strategy, seed).Restore(StrategyCatalog.Create(strategy)!);
            var played = Enumerable.Range(0, pauseAfter).Select(_ => semester.PlayDay()).ToList();

            var saved = SemesterState.Capture(strategy, semester, random);
            var (continued, _) = saved.Restore(StrategyCatalog.Create(strategy)!);
            played.AddRange(PlayToTheEnd(continued));

            Assert.Equal(Describe(uninterrupted), Describe(played));
        }
    }

    [Fact]
    public void Capture_CopiesTheState()
    {
        var (semester, random) = Start("always-attend", 9).Restore(new AlwaysAttendStrategy());
        semester.PlayDay();

        var saved = SemesterState.Capture("always-attend", semester, random);
        semester.PlayDay();

        Assert.Single(saved.History);
        Assert.NotEqual(random.State, saved.RandomState);
    }

    private static SemesterState Start(string strategy, ulong seed)
    {
        var random = new SeededRandomSource(seed);
        var rules = new RandomRuleProvider(random).GetRules();
        return SemesterState.New(strategy, rules, random.State);
    }

    private static List<DayResult> PlayToTheEnd(Semester semester)
    {
        var days = new List<DayResult>();
        while (!semester.IsOver)
            days.Add(semester.PlayDay());
        return days;
    }

    private static IEnumerable<int> PausePoints(int daysPlayed) =>
        new[] { 0, 1, daysPlayed / 2, daysPlayed - 1 }.Where(day => day >= 0 && day < daysPlayed).Distinct();

    // Records compare arrays by reference, so compare a readable rendering of every day instead.
    private static string[] Describe(IEnumerable<DayResult> days) =>
        days.Select(day => $"{day.Day}: {string.Join(" ", day.Lessons.Select(l => l.Code))} = {day.TotalPleasure}").ToArray();
}
