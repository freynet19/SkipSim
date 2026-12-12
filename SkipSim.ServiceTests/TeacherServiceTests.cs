using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using SkipSim.StudentClient;
using SkipSim.Contracts;
using SkipSim.Core;
using SkipSim.ServiceTests.Infrastructure;

namespace SkipSim.ServiceTests;

public class TeacherServiceTests : IDisposable
{
    // Long enough for a record still in the queue, short enough for a missing one not to slow the tests down.
    private readonly HistoryApp _history = new(readTimeout: TimeSpan.FromSeconds(1));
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
        Assert.True(await _history.WaitForAsync(_semester, 0, Subject.English));
        Assert.False(await _history.WaitForAsync(_semester, 1, Subject.English));
    }

    [Fact]
    public async Task ReadsYesterday_EvenWhileItsRecordIsStillInTheQueue()
    {
        // Calculus's records take a while to reach History; Physics asks whenever Calculus was asked the day before.
        using var calculus = new TeacherApp(Subject.Calculus, new TeacherRule(TeacherRuleType.Random50),
            SequenceRandomSource.Asks(true), _history, queueDelay: TimeSpan.FromMilliseconds(300));
        using var physics = new TeacherApp(
            Subject.Physics, new TeacherRule(TeacherRuleType.ConditionalA, Subject.Calculus), NoRandomness(), _history);

        await AttendAsync(calculus.CreateClient(), 0, attending: true);
        var nextDay = await AttendAsync(physics.CreateClient(), 1, attending: true);

        Assert.Equal(new LessonResponse(WasAsked: true, Caught: false), nextDay);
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
    public async Task FailedPublish_IsAnError_AndTheRetrySendsTheSameDecision()
    {
        // One random number only: a retry that flipped the coin again would run out of numbers.
        using var teacher = new TeacherApp(
            Subject.English, new TeacherRule(TeacherRuleType.Random50), SequenceRandomSource.Asks(true), _history);
        teacher.Queue.FailNextPublish();
        var client = teacher.CreateClient();

        // The student doesn't get an answer History may never learn about.
        var failed = await client.PostAsJsonAsync(Routes.Lesson(_semester, 0), new LessonRequest(true));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, failed.StatusCode);
        Assert.Empty(teacher.Queue.Published);

        var retried = await AttendAsync(client, 0, attending: true);

        Assert.Equal(new LessonResponse(WasAsked: true, Caught: false), retried);
        Assert.True(await _history.WaitForAsync(_semester, 0, Subject.English));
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
    public async Task MissingYesterday_ReturnsServiceUnavailableWithoutPublishing()
    {
        using var teacher = new TeacherApp(
            Subject.Physics, new TeacherRule(TeacherRuleType.ConditionalA, Subject.Calculus), NoRandomness(), _history);
        var client = teacher.CreateClient();

        var response = await client.PostAsJsonAsync(Routes.Lesson(_semester, 3), new LessonRequest(true));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Contains("Calculus was asked on day 2", await response.Content.ReadAsStringAsync());
        Assert.Empty(teacher.Queue.Published);
    }

    [Fact]
    public async Task StudentRetriesTheLesson_WhenYesterdayArrivesAfterTheFirstReadTimeout()
    {
        using var history = new HistoryApp(TimeSpan.FromMilliseconds(100));
        using var teacher = new TeacherApp(
            Subject.Physics, new TeacherRule(TeacherRuleType.ConditionalA, Subject.Calculus), NoRandomness(), history);
        var services = new ServiceCollection();
        var retries = 0;
        services.AddHttpClient(ServiceNames.Teacher(Subject.Physics), http => http.BaseAddress = teacher.Server.BaseAddress)
            .ConfigurePrimaryHttpMessageHandler(() => teacher.Server.CreateHandler())
            .AddStandardResilienceHandler(options =>
            {
                options.Retry.Delay = TimeSpan.Zero;
                options.Retry.OnRetry = _ =>
                {
                    retries++;
                    history.Handler.Handle(new HistoryRecord(_semester, 0, Subject.Calculus, true));
                    return ValueTask.CompletedTask;
                };
            });
        using var provider = services.BuildServiceProvider();
        var student = new TeacherClient(provider.GetRequiredService<IHttpClientFactory>());

        var lesson = await student.AttendAsync(_semester, 1, Subject.Physics, true, CancellationToken.None);

        Assert.Equal(1, retries);
        Assert.True(lesson.WasAsked);
        Assert.Equal(new HistoryRecord(_semester, 1, Subject.Physics, true), Assert.Single(teacher.Queue.Published));
    }

    private async Task<LessonResponse> AttendAsync(HttpClient client, int day, bool attending, Guid? semester = null)
    {
        var response = await client.PostAsJsonAsync(Routes.Lesson(semester ?? _semester, day), new LessonRequest(attending));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<LessonResponse>())!;
    }

    private static SequenceRandomSource NoRandomness() => new([]);
}
