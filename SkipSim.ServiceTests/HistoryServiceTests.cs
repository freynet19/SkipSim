using System.Net;
using System.Net.Http.Json;
using SkipSim.Contracts;
using SkipSim.Core;
using SkipSim.ServiceTests.Infrastructure;

namespace SkipSim.ServiceTests;

public class HistoryServiceTests : IDisposable
{
    private readonly HistoryApp _history = new();
    private readonly HttpClient _client;
    private readonly Guid _semester = Guid.NewGuid();

    public HistoryServiceTests() => _client = _history.CreateClient();

    public void Dispose() => _history.Dispose();

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RecordedAnswer_CanBeReadBack(bool asked)
    {
        var put = await _client.PutAsJsonAsync(Routes.Asked(_semester, 3, Subject.Physics), new AskedRecord(asked));
        var record = await _client.GetFromJsonAsync<AskedRecord>(Routes.Asked(_semester, 3, Subject.Physics));

        Assert.Equal(HttpStatusCode.NoContent, put.StatusCode);
        Assert.Equal(asked, record!.Asked);
    }

    [Fact]
    public async Task NothingRecorded_IsNotFound()
    {
        var response = await _client.GetAsync(Routes.Asked(_semester, 0, Subject.Physics));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task RecordsAreKeptPerSemesterDayAndSubject()
    {
        await _client.PutAsJsonAsync(Routes.Asked(_semester, 0, Subject.Physics), new AskedRecord(true));

        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(Routes.Asked(Guid.NewGuid(), 0, Subject.Physics))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(Routes.Asked(_semester, 1, Subject.Physics))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(Routes.Asked(_semester, 0, Subject.English))).StatusCode);
    }

    [Fact]
    public async Task RecordingTheSameAnswerAgain_IsAccepted()
    {
        await _client.PutAsJsonAsync(Routes.Asked(_semester, 0, Subject.Physics), new AskedRecord(true));

        var again = await _client.PutAsJsonAsync(Routes.Asked(_semester, 0, Subject.Physics), new AskedRecord(true));

        Assert.Equal(HttpStatusCode.NoContent, again.StatusCode);
    }

    [Fact]
    public async Task ChangingARecordedAnswer_IsRejected()
    {
        await _client.PutAsJsonAsync(Routes.Asked(_semester, 0, Subject.Physics), new AskedRecord(true));

        var change = await _client.PutAsJsonAsync(Routes.Asked(_semester, 0, Subject.Physics), new AskedRecord(false));
        var record = await _client.GetFromJsonAsync<AskedRecord>(Routes.Asked(_semester, 0, Subject.Physics));

        Assert.Equal(HttpStatusCode.Conflict, change.StatusCode);
        Assert.True(record!.Asked);
    }

    [Fact]
    public async Task NegativeDay_IsRejected()
    {
        var response = await _client.PutAsJsonAsync(Routes.Asked(_semester, -1, Subject.Physics), new AskedRecord(true));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("Chemistry")]
    [InlineData("99")]
    public async Task UnknownSubject_IsRejected(string subject)
    {
        var url = $"/semesters/{_semester}/days/0/subjects/{subject}";

        var get = await _client.GetAsync(url);
        var put = await _client.PutAsJsonAsync(url, new AskedRecord(true));

        Assert.Equal(HttpStatusCode.BadRequest, get.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, put.StatusCode);
    }
}
