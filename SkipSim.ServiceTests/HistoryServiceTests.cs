using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using SkipSim.Contracts;
using SkipSim.Core;
using SkipSim.ServiceTests.Infrastructure;

namespace SkipSim.ServiceTests;

public class HistoryServiceTests : IDisposable
{
    private static readonly TimeSpan ReadTimeout = TimeSpan.FromMilliseconds(300);

    private readonly HistoryApp _history = new(ReadTimeout);
    private readonly HttpClient _client;
    private readonly Guid _semester = Guid.NewGuid();

    public HistoryServiceTests() => _client = _history.CreateClient();

    public void Dispose() => _history.Dispose();

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ReceivedRecord_CanBeReadBack(bool asked)
    {
        Assert.True(_history.Handler.Handle(new HistoryRecord(_semester, 3, Subject.Physics, asked)));

        var record = await _client.GetFromJsonAsync<HistoryRecord>(Routes.Asked(_semester, 3, Subject.Physics));

        Assert.Equal(new HistoryRecord(_semester, 3, Subject.Physics, asked), record);
    }

    [Fact]
    public async Task Read_WaitsForARecordStillOnItsWay()
    {
        using var history = new HistoryApp(TimeSpan.FromSeconds(10));
        var client = history.CreateClient();

        var read = client.GetAsync(Routes.Asked(_semester, 0, Subject.Physics));
        await Task.Delay(200);
        Assert.False(read.IsCompleted);
        history.Handler.Handle(new HistoryRecord(_semester, 0, Subject.Physics, true));
        using var response = await read;

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True((await response.Content.ReadFromJsonAsync<HistoryRecord>())!.Asked);
    }

    [Fact]
    public async Task NothingArrived_IsNotFound_AfterTheTimeout()
    {
        var stopwatch = Stopwatch.StartNew();

        var response = await _client.GetAsync(Routes.Asked(_semester, 0, Subject.Physics));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.True(stopwatch.Elapsed >= ReadTimeout - TimeSpan.FromMilliseconds(50), $"Answered after {stopwatch.Elapsed}");
    }

    [Fact]
    public async Task RecordsAreKeptPerSemesterDayAndSubject()
    {
        _history.Handler.Handle(new HistoryRecord(_semester, 0, Subject.Physics, true));

        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(Routes.Asked(Guid.NewGuid(), 0, Subject.Physics))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(Routes.Asked(_semester, 1, Subject.Physics))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(Routes.Asked(_semester, 0, Subject.English))).StatusCode);
    }

    [Fact]
    public void RedeliveredRecord_IsAccepted()
    {
        var record = new HistoryRecord(_semester, 0, Subject.Physics, true);
        _history.Handler.Handle(record);

        Assert.True(_history.Handler.Handle(record));
    }

    [Fact]
    public async Task RecordContradictingTheStoredOne_IsDropped()
    {
        _history.Handler.Handle(new HistoryRecord(_semester, 0, Subject.Physics, true));

        var accepted = _history.Handler.Handle(new HistoryRecord(_semester, 0, Subject.Physics, false));
        var record = await _client.GetFromJsonAsync<HistoryRecord>(Routes.Asked(_semester, 0, Subject.Physics));

        Assert.False(accepted);
        Assert.True(record!.Asked);
    }

    [Fact]
    public void InvalidRecords_AreDropped()
    {
        Assert.False(_history.Handler.Handle(new HistoryRecord(_semester, -1, Subject.Physics, true)));
        Assert.False(_history.Handler.Handle(new HistoryRecord(_semester, 0, (Subject)99, true)));
    }

    [Fact]
    public async Task NegativeDay_IsRejected()
    {
        var response = await _client.GetAsync(Routes.Asked(_semester, -1, Subject.Physics));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("Chemistry")]
    [InlineData("99")]
    public async Task UnknownSubject_IsRejected(string subject)
    {
        var response = await _client.GetAsync($"/semesters/{_semester}/days/0/subjects/{subject}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Writing_OverHttp_IsNotPossible()
    {
        var response = await _client.PutAsJsonAsync(
            Routes.Asked(_semester, 0, Subject.Physics), new HistoryRecord(_semester, 0, Subject.Physics, true));

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
    }
}
