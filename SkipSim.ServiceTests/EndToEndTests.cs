using SkipSim.Contracts;
using SkipSim.Core;
using SkipSim.ServiceTests.Infrastructure;
using SkipSim.Strategies;
using SkipSim.StudentClient;

namespace SkipSim.ServiceTests;

public class EndToEndTests : IDisposable
{
    // Two coin-flipping teachers drive the rest through ConditionalA and XorAB chains.
    private static readonly TeacherRule[] Rules =
    [
        new(TeacherRuleType.Random50),                                         // Calculus
        new(TeacherRuleType.ConditionalA, Subject.Calculus),                   // LinearAlgebra
        new(TeacherRuleType.XorAB, Subject.Calculus, Subject.Physics),         // DiscreteMath
        new(TeacherRuleType.ConditionalA, Subject.DiscreteMath),               // Programming
        new(TeacherRuleType.Random50),                                         // Physics
        new(TeacherRuleType.XorAB, Subject.LinearAlgebra, Subject.English)     // English
    ];

    private readonly HistoryApp _history = new();
    private readonly Dictionary<string, TeacherApp> _teachers = [];

    public void Dispose()
    {
        foreach (var teacher in _teachers.Values)
            teacher.Dispose();
        _history.Dispose();
    }

    [Theory]
    [InlineData("always-attend")] // all 100 days
    [InlineData("quiet-streak")]  // skips, and with these rules gets caught
    public async Task SemesterOverHttp_PlaysExactlyLikeTheLocalEngine(string strategy)
    {
        // Each coin-flipping teacher gets its own numbers; the local engine draws the same numbers in subject order.
        var coins = Subjects.All.ToDictionary(subject => subject, subject => Draw(seed: (ulong)subject + 1));
        // Records take a little while through the queue, so the next day's reads really have to wait for them.
        foreach (var subject in Subjects.All)
            _teachers[ServiceNames.Teacher(subject)] = new TeacherApp(subject, Rules[(int)subject],
                new SequenceRandomSource(coins[subject]), _history, queueDelay: TimeSpan.FromMilliseconds(20));

        // Start every in-memory host up front: they start lazily, and the six parallel requests of the first day
        // could otherwise race to start the History host and end up with several separate ones.
        _ = _history.Server;
        foreach (var teacher in _teachers.Values)
            _ = teacher.Server;

        var remote = new RemoteSemester(
            new Student(StrategyCatalog.Create(strategy)!), new TeacherClient(new InMemoryTeachers(_teachers)));
        var remoteDays = new List<DayResult>();
        while (!remote.Student.IsOver)
            remoteDays.Add(await remote.PlayDayAsync(CancellationToken.None));

        var localNumbers = Enumerable.Range(0, Semester.DefaultDays).SelectMany(day =>
            Subjects.All.Where(subject => Rules[(int)subject].Type == TeacherRuleType.Random50).Select(subject => coins[subject][day]));
        var local = new Semester(StrategyCatalog.Create(strategy)!, new Teachers(Rules, new SequenceRandomSource(localNumbers)));
        var localDays = new List<DayResult>();
        while (!local.IsOver)
            localDays.Add(local.PlayDay());

        Assert.Equal(Describe(localDays), Describe(remoteDays));
        await AssertHistoryAgreesWithTheStudentAsync(remote.Id, remoteDays);
    }

    // Every teacher recorded every played day, and what the student learned matches it.
    private async Task AssertHistoryAgreesWithTheStudentAsync(Guid semesterId, IEnumerable<DayResult> days)
    {
        foreach (var day in days)
        foreach (var subject in Subjects.All)
        {
            var asked = await _history.WaitForAsync(semesterId, day.Day, subject); // the last day may still be on its way
            var lesson = day.Lessons[(int)subject];
            Assert.NotNull(asked);
            Assert.Equal(lesson, LessonResult.Resolve(lesson.Attended, asked.Value));
        }
    }

    private static double[] Draw(ulong seed)
    {
        var random = new SeededRandomSource(seed);
        return Enumerable.Range(0, Semester.DefaultDays).Select(_ => random.NextDouble()).ToArray();
    }

    private static string[] Describe(IEnumerable<DayResult> days) =>
        days.Select(day => $"{day.Day}: {string.Join(" ", day.Lessons.Select(l => l.Code))} = {day.TotalPleasure}").ToArray();
}
