using SkipSim.IntegrationTests.Infrastructure;

namespace SkipSim.IntegrationTests;

// Tests of one class run one after another, so each can start from an empty database.
public class LatestUnfinishedTests(PostgresFixture database) : IClassFixture<PostgresFixture>, IAsyncLifetime
{
    public Task InitializeAsync() => database.DeleteAllSemestersAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task NoSemesters_NothingToResume()
    {
        Assert.Null(await database.Repository.FindLatestUnfinishedAsync());
    }

    [Fact]
    public async Task PicksTheMostRecentlyPlayedUnfinishedSemester()
    {
        var first = await database.Repository.StartAsync(Semesters.New("always-attend", seed: 1));
        var second = await database.Repository.StartAsync(Semesters.New("always-attend", seed: 2));
        Assert.Equal(second.Id, await database.Repository.FindLatestUnfinishedAsync());

        await database.Repository.PlayAndSaveAsync(first, days: 1);

        Assert.Equal(first.Id, await database.Repository.FindLatestUnfinishedAsync());
    }

    [Fact]
    public async Task FinishedSemesters_AreNotResumed()
    {
        var complete = await database.Repository.StartAsync(Semesters.New("always-attend", seed: 1, days: 3));
        await database.Repository.PlayAndSaveAsync(complete);
        var expelled = await database.Repository.StartAsync(Semesters.New("always-skip", seed: 5));
        await database.Repository.PlayAndSaveAsync(expelled);

        Assert.True(complete.Semester.IsOver && !complete.Semester.Expelled);
        Assert.True(expelled.Semester.Expelled);
        Assert.Null(await database.Repository.FindLatestUnfinishedAsync());

        var unfinished = await database.Repository.StartAsync(Semesters.New("always-attend", seed: 1));
        Assert.Equal(unfinished.Id, await database.Repository.FindLatestUnfinishedAsync());
    }
}
