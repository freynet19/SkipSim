using System.Net;
using System.Net.Http.Json;
using SkipSim.Contracts;
using SkipSim.Core;
using SkipSim.ServiceTests.Infrastructure;

namespace SkipSim.ServiceTests;

public class TeacherServiceTests : IDisposable
{
    private readonly HistoryApp _history = new();
    private readonly Guid _semester = Guid.NewGuid();

    public void Dispose() => _history.Dispose();

    [Fact]
    public async Task FollowsItsRule_UsingYesterdayFromHistory()
    {
        // Physics asks whenever Calculus was asked the day before.
        using var teacher = new TeacherApp(
            Subject.Physics, new TeacherRule(TeacherRuleType.ConditionalA, Subject.Calculus), NoRandomness(), _history);
        _history.Store.TryRecord(_semester, 0, Subject.Calculus, asked: true);
        _history.Store.TryRecord(_semester, 1, Subject.Calculus, asked: false);
        var client = teacher.CreateClient();

        var answers = new List<bool?>();
        for (var day = 0; day < 3; day++)
            answers.Add((await AttendAsync(client, day, attending: true)).WasAsked);

        Assert.Equal([false, true, false], answers); // day 0 has no "yesterday": nobody counts as asked
    }

    [Fact]
    public async Task RecordsItsDecisionInHistory()
    {
        using var teacher = new TeacherApp(
            Subject.English, new TeacherRule(TeacherRuleType.Random50), SequenceRandomSource.Asks(true, false), _history);
        var client = teacher.CreateClient();

        await AttendAsync(client, 0, attending: false);
        await AttendAsync(client, 1, attending: true);

        // Recorded even for the skipped lesson: History knows what the student doesn't.
        Assert.True(_history.Store.Find(_semester, 0, Subject.English));
        Assert.False(_history.Store.Find(_semester, 1, Subject.English));
    }

    [Fact]
    public async Task SkippingStudent_OnlyLearnsAboutBeingAskedByGettingCaught()
    {
        using var teacher = new TeacherApp(
            Subject.English, new TeacherRule(TeacherRuleType.Random50), SequenceRandomSource.Asks(false, true), _history);
        var client = teacher.CreateClient();

        var notAsked = await AttendAsync(client, 0, attending: false);
        var asked = await AttendAsync(client, 1, attending: false);

        Assert.Equal(new LessonResponse(WasAsked: null, Caught: false), notAsked);
        Assert.Equal(new LessonResponse(WasAsked: null, Caught: true), asked);
    }

    [Fact]
    public async Task AskingAboutTheSameDayAgain_GivesTheSameDecision()
    {
        // Only one random number: deciding the day twice would run out of them.
        using var teacher = new TeacherApp(
            Subject.English, new TeacherRule(TeacherRuleType.Random50), SequenceRandomSource.Asks(true), _history);
        var client = teacher.CreateClient();

        var first = await AttendAsync(client, 0, attending: true);
        var again = await AttendAsync(client, 0, attending: true);
        var skipping = await AttendAsync(client, 0, attending: false);

        Assert.Equal(new LessonResponse(WasAsked: true, Caught: false), first);
        Assert.Equal(first, again);
        Assert.Equal(new LessonResponse(WasAsked: null, Caught: true), skipping);
    }

    [Fact]
    public async Task FailedRecording_IsFinishedByTheRetry_WithTheSameDecision()
    {
        // One random number only: a retry that flipped the coin again would run out of numbers.
        using var teacher = new TeacherApp(
            Subject.English, new TeacherRule(TeacherRuleType.Random50), SequenceRandomSource.Asks(true), _history)
        {
            HistoryConnection = inner => new RejectFirstWrite(inner)
        };
        var client = teacher.CreateClient();

        var failed = await client.PostAsJsonAsync(Routes.Lesson(_semester, 0), new LessonRequest(true));
        Assert.False(failed.IsSuccessStatusCode);
        Assert.Null(_history.Store.Find(_semester, 0, Subject.English));

        var retried = await AttendAsync(client, 0, attending: true);

        Assert.Equal(new LessonResponse(WasAsked: true, Caught: false), retried);
        Assert.True(_history.Store.Find(_semester, 0, Subject.English));
    }

    [Fact]
    public async Task DrawsItsHiddenRuleOncePerSemester()
    {
        var draws = 0;
        using var teacher = new TeacherApp(Subject.English, () =>
        {
            draws++;
            return new TeacherRule(TeacherRuleType.ConditionalA, Subject.English);
        }, NoRandomness(), _history);
        var client = teacher.CreateClient();

        await AttendAsync(client, 0, attending: true);
        await AttendAsync(client, 1, attending: true);
        await AttendAsync(client, 0, attending: true, Guid.NewGuid());

        Assert.Equal(2, draws);
    }

    [Fact]
    public async Task MissingYesterday_IsAConflict_NotAGuess()
    {
        using var teacher = new TeacherApp(
            Subject.Physics, new TeacherRule(TeacherRuleType.ConditionalA, Subject.Calculus), NoRandomness(), _history);
        var client = teacher.CreateClient();

        var response = await client.PostAsJsonAsync(Routes.Lesson(_semester, 3), new LessonRequest(true));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("Calculus was asked on day 2", await response.Content.ReadAsStringAsync());
        Assert.Null(_history.Store.Find(_semester, 3, Subject.Physics));
    }

    private async Task<LessonResponse> AttendAsync(HttpClient client, int day, bool attending, Guid? semester = null)
    {
        var response = await client.PostAsJsonAsync(Routes.Lesson(semester ?? _semester, day), new LessonRequest(attending));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<LessonResponse>())!;
    }

    private static SequenceRandomSource NoRandomness() => new([]);
}
