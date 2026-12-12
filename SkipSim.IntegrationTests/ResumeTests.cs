using SkipSim.Core;
using SkipSim.IntegrationTests.Infrastructure;

namespace SkipSim.IntegrationTests;

public class ResumeTests(PostgresFixture database) : IClassFixture<PostgresFixture>
{
    public static TheoryData<string, ulong> Runs => new()
    {
        { "always-attend", 3 }, // all 100 days, Random50 teachers draw from the generator every day
        { "quiet-streak", 4 },  // all 100 days, decisions depend on the history
        { "quiet-streak", 8 },  // all 100 days
        { "quiet-streak", 2 }   // ends with an expulsion on day 64
    };

    [Theory]
    [MemberData(nameof(Runs))]
    public async Task ContinuingFromTheDatabase_MatchesAnUninterruptedRun(string strategy, ulong seed)
    {
        var uninterrupted = Semesters.Open(0, Semesters.New(strategy, seed));
        var expected = new List<DayResult>();
        while (!uninterrupted.Semester.IsOver)
            expected.Add(uninterrupted.Semester.PlayDay());

        foreach (var pauseAfter in new[] { 0, 1, expected.Count / 2, expected.Count - 1 })
        {
            var beforePause = await database.Repository.StartAsync(Semesters.New(strategy, seed));
            var played = await database.Repository.PlayAndSaveAsync(beforePause, days: pauseAfter);

            // A fresh "process": nothing survives the pause except what is in the database.
            var resumed = Semesters.Open(beforePause.Id, (await database.Repository.LoadAsync(beforePause.Id))!);
            played.AddRange(await database.Repository.PlayAndSaveAsync(resumed));

            Assert.Equal(Semesters.Describe(expected), Semesters.Describe(played));
            Semesters.AssertSame(uninterrupted.Capture(), await database.Repository.LoadAsync(beforePause.Id));
        }
    }
}
