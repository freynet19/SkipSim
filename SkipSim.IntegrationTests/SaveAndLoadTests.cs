using SkipSim.Core;
using SkipSim.IntegrationTests.Infrastructure;

namespace SkipSim.IntegrationTests;

public class SaveAndLoadTests(PostgresFixture database) : IClassFixture<PostgresFixture>
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(50)]
    [InlineData(99)]
    [InlineData(100)]
    public async Task StateSavedOnDayD_LoadsBackIdentical(int day)
    {
        // always-attend is never caught, so this semester really lasts all 100 days.
        var played = await database.Repository.StartAsync(Semesters.New("always-attend", seed: 3));
        await database.Repository.PlayAndSaveAsync(played, days: day);

        var loaded = await database.Repository.LoadAsync(played.Id);

        Assert.Equal(day, played.Semester.DaysPlayed);
        Semesters.AssertSame(played.Capture(), loaded);
    }

    [Fact]
    public async Task ExpelledSemester_LoadsBackIdentical()
    {
        var played = await database.Repository.StartAsync(Semesters.New("always-skip", seed: 5));
        await database.Repository.PlayAndSaveAsync(played);

        var loaded = await database.Repository.LoadAsync(played.Id);

        Assert.True(played.Semester.Expelled);
        Semesters.AssertSame(played.Capture(), loaded);
    }

    [Fact]
    public async Task EveryDayIsSavedAsSoonAsItIsPlayed()
    {
        var played = await database.Repository.StartAsync(Semesters.New("quiet-streak", seed: 4));

        for (var day = 1; day <= 5; day++)
        {
            await database.Repository.PlayAndSaveAsync(played, days: 1);
            var loaded = await database.Repository.LoadAsync(played.Id);

            Assert.Equal(day, loaded!.History.Count);
            Assert.Equal(played.Semester.TotalPleasure, loaded.TotalPleasure);
        }
    }

    [Fact]
    public async Task SavingADayTwice_IsRejected()
    {
        var played = await database.Repository.StartAsync(Semesters.New("always-attend", seed: 3));
        await database.Repository.PlayAndSaveAsync(played, days: 1);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => database.Repository.SaveDayAsync(played.Id, played.Capture()));
    }

    [Fact]
    public async Task UnknownSemester_LoadsAsNull()
    {
        Assert.Null(await database.Repository.LoadAsync(int.MaxValue));
    }
}
