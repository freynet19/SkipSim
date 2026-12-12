using Microsoft.Extensions.Options;
using SkipSim.Contracts;
using SkipSim.Core;

namespace SkipSim.Teacher;

/// <summary>
///     One subject's teacher. For every semester it draws a hidden rule on the first lesson, then decides once a day
///     whether to ask: it reads yesterday from the History service and sends today's decision there through the queue.
/// </summary>
public sealed class TeacherDesk(
    IOptions<TeacherOptions> options,
    Func<TeacherRule> drawRule,
    IRandomSource random,
    IHistoryRecordPublisher publisher,
    ILogger<TeacherDesk> logger)
{
    private readonly Dictionary<Guid, (TeacherRule Rule, Dictionary<int, bool> AskedByDay)> _semesters = [];

    // Lessons are handled one at a time: a day is decided exactly once and the random source is never shared.
    private readonly SemaphoreSlim _lock = new(1, 1);

    public Subject Subject => options.Value.Subject!.Value;

    public async Task<LessonResult> TeachAsync(
        Guid semesterId, int day, bool attending, HistoryClient history, CancellationToken cancellationToken)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            var asked = await DecideAsync(semesterId, day, history, cancellationToken);
            // A retry republishes the cached decision if the previous publish failed.
            await publisher.PublishAsync(new HistoryRecord(semesterId, day, Subject, asked), cancellationToken);
            return LessonResult.Resolve(attending, asked);
        }
        finally
        {
            _lock.Release();
        }
    }

    // A day is decided once: asking about it again (e.g. a retried request) gets the same decision, not a new coin flip.
    private async Task<bool> DecideAsync(Guid semesterId, int day, HistoryClient history, CancellationToken cancellationToken)
    {
        if (!_semesters.TryGetValue(semesterId, out var semester))
        {
            _semesters[semesterId] = semester = (drawRule(), []);
            logger.LogInformation("Semester {SemesterId}: {Subject} teacher's hidden rule is {Rule}", semesterId, Subject, semester.Rule);
        }

        if (!semester.AskedByDay.TryGetValue(day, out var asked))
        {
            var yesterday = new Dictionary<Subject, bool>(); // first day: nobody was asked "yesterday"
            if (day > 0)
                foreach (var subject in semester.Rule.DependsOn)
                    yesterday[subject] = await history.GetAskedAsync(semesterId, day - 1, subject, cancellationToken);

            asked = semester.Rule.ShouldAsk(subject => yesterday.GetValueOrDefault(subject), random);
            semester.AskedByDay[day] = asked;
            logger.LogInformation("Semester {SemesterId}, day {Day}: {Subject} teacher {Decision}",
                semesterId, day, Subject, asked ? "asks" : "doesn't ask");
        }

        return asked;
    }
}
