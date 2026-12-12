using SkipSim.Core;
using SkipSim.Persistence;
using SkipSim.Strategies;

namespace SkipSim.IntegrationTests.Infrastructure;

internal static class Semesters
{
    public static SemesterState New(string strategy, ulong seed, int days = Semester.DefaultDays)
    {
        var random = new SeededRandomSource(seed);
        var rules = new RandomRuleProvider(random).GetRules();
        return SemesterState.New(strategy, rules, random.State, days);
    }

    public static async Task<PlayedSemester> StartAsync(this ISemesterRepository repository, SemesterState state)
    {
        var id = await repository.CreateAsync(state);
        return Open(id, state);
    }

    public static PlayedSemester Open(int id, SemesterState state)
    {
        var (semester, random) = state.Restore(StrategyCatalog.Create(state.Strategy)!);
        return new PlayedSemester(id, state.Strategy, semester, random);
    }

    /// <summary>Plays up to <paramref name="days" /> days (fewer if the semester ends), saving each one like the app does.</summary>
    public static async Task<List<DayResult>> PlayAndSaveAsync(
        this ISemesterRepository repository, PlayedSemester played, int days = int.MaxValue)
    {
        var results = new List<DayResult>();
        while (results.Count < days && !played.Semester.IsOver)
        {
            results.Add(played.Semester.PlayDay());
            await repository.SaveDayAsync(played.Id, played.Capture());
        }

        return results;
    }

    // Records compare arrays by reference, so compare a readable rendering of every day instead.
    public static string[] Describe(IEnumerable<DayResult> days) =>
        days.Select(day => $"{day.Day}: {string.Join(" ", day.Lessons.Select(l => l.Code))} = {day.TotalPleasure}").ToArray();

    public static void AssertSame(SemesterState expected, SemesterState? actual)
    {
        Assert.NotNull(actual);
        Assert.Equal(expected.Strategy, actual.Strategy);
        Assert.Equal(expected.Days, actual.Days);
        Assert.Equal(expected.Rules, actual.Rules);
        Assert.Equal(expected.AskedYesterday, actual.AskedYesterday);
        Assert.Equal(expected.RandomState, actual.RandomState);
        Assert.Equal(expected.History.Count, actual.History.Count);
        for (var day = 0; day < expected.History.Count; day++)
            Assert.Equal(expected.History[day], actual.History[day]);
        Assert.Equal(expected.TotalPleasure, actual.TotalPleasure);
        Assert.Equal(expected.Expelled, actual.Expelled);
    }
}
