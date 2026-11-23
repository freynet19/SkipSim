using Microsoft.EntityFrameworkCore;
using SkipSim.Core;
using SkipSim.Persistence.Entities;

namespace SkipSim.Persistence;

public sealed class SemesterRepository(IDbContextFactory<SkipSimDbContext> contexts, TimeProvider timeProvider)
    : ISemesterRepository
{
    public async Task PrepareDatabaseAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await db.Database.MigrateAsync(cancellationToken);
    }

    public async Task<int> CreateAsync(SemesterState state, CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var now = timeProvider.GetUtcNow();
        var semester = new SemesterEntity
        {
            Strategy = state.Strategy,
            Days = state.Days,
            AskedYesterday = [],
            StartedAt = now,
            Rules = state.Rules.Select((rule, subject) => new TeacherRuleEntity
            {
                Subject = (Subject)subject,
                Type = rule.Type,
                ConditionA = rule.ConditionA,
                ConditionB = rule.ConditionB
            }).ToList(),
            Lessons = state.History.SelectMany((lessons, day) => ToEntities(day, lessons)).ToList()
        };
        UpdateProgress(semester, state, now);

        db.Semesters.Add(semester);
        await db.SaveChangesAsync(cancellationToken);
        return semester.Id;
    }

    public async Task SaveDayAsync(int semesterId, SemesterState state, CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var semester = await db.Semesters.SingleAsync(s => s.Id == semesterId, cancellationToken);

        var day = state.History.Count - 1;
        if (day != semester.DaysPlayed)
            throw new InvalidOperationException(
                $"Semester {semesterId} has {semester.DaysPlayed} day(s) saved, so day {semester.DaysPlayed} must be saved next, not day {day}.");

        // The earlier lessons aren't loaded: the collection only carries the new rows, EF Core fills in their semester id.
        semester.Lessons.AddRange(ToEntities(day, state.History[day]));
        UpdateProgress(semester, state, timeProvider.GetUtcNow());

        await db.SaveChangesAsync(cancellationToken); // one SaveChanges = one transaction: the whole day or nothing
    }

    public async Task<SemesterState?> LoadAsync(int semesterId, CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var semester = await db.Semesters
            .AsNoTracking()
            .Include(s => s.Rules)
            .Include(s => s.Lessons)
            .AsSplitQuery()
            .SingleOrDefaultAsync(s => s.Id == semesterId, cancellationToken);
        if (semester is null)
            return null;

        var rules = semester.Rules
            .OrderBy(rule => rule.Subject)
            .Select(rule => new TeacherRule(rule.Type, rule.ConditionA, rule.ConditionB))
            .ToArray();
        var history = semester.Lessons
            .GroupBy(lesson => lesson.Day)
            .OrderBy(day => day.Key)
            .Select(day => day
                .OrderBy(lesson => lesson.Subject)
                .Select(lesson => new LessonResult(lesson.Attended, lesson.WasAsked, lesson.Caught))
                .ToArray())
            .ToArray();

        return new SemesterState(
            semester.Strategy,
            semester.Days,
            rules,
            semester.AskedYesterday,
            unchecked((ulong)semester.RandomState),
            history,
            semester.TotalPleasure,
            semester.Expelled);
    }

    public async Task<int?> FindLatestUnfinishedAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        return await db.Semesters
            .Where(s => !s.Expelled && s.DaysPlayed < s.Days)
            .OrderByDescending(s => s.UpdatedAt)
            .ThenByDescending(s => s.Id)
            .Select(s => (int?)s.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static IEnumerable<LessonEntity> ToEntities(int day, LessonResult[] lessons) =>
        lessons.Select((lesson, subject) => new LessonEntity
        {
            Day = day,
            Subject = (Subject)subject,
            Attended = lesson.Attended,
            WasAsked = lesson.WasAsked,
            Caught = lesson.Caught
        });

    private static void UpdateProgress(SemesterEntity semester, SemesterState state, DateTimeOffset now)
    {
        semester.DaysPlayed = state.History.Count;
        semester.TotalPleasure = state.TotalPleasure;
        semester.Expelled = state.Expelled;
        semester.AskedYesterday = state.AskedYesterday.ToArray();
        semester.RandomState = unchecked((long)state.RandomState);
        semester.UpdatedAt = now;
    }
}
