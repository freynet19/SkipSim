using Microsoft.Extensions.Options;
using Npgsql;
using SkipSim.Core;
using SkipSim.Persistence;
using SkipSim.Strategies;

namespace SkipSim.Worker;

/// <summary>Starts or resumes a semester according to the run mode, and saves it day by day.</summary>
public sealed class SemesterSessions(
    ISemesterRepository repository,
    Func<IRandomSource, ITeacherRuleProvider> ruleProviders,
    IOptions<SimulationOptions> options)
{
    public async Task<SemesterSession> OpenAsync(CancellationToken cancellationToken)
    {
        try
        {
            await repository.PrepareDatabaseAsync(cancellationToken);
            return options.Value.Mode == RunMode.Resume
                ? await ResumeAsync(cancellationToken)
                : await StartNewAsync(cancellationToken);
        }
        catch (Exception ex) when (IsDatabaseFailure(ex))
        {
            throw new SessionException(
                $"Can't reach PostgreSQL ({ex.Message}). Start it with `docker compose up -d`.", ex);
        }
    }

    public async Task SaveDayAsync(SemesterSession session)
    {
        try
        {
            // The engine has already moved on to the next day; never leave that day half-saved because of a stop request.
            await repository.SaveDayAsync(session.Id, session.Capture(), CancellationToken.None);
        }
        catch (Exception ex) when (IsDatabaseFailure(ex))
        {
            var day = session.Semester.DaysPlayed;
            throw new SessionException(
                $"Lost PostgreSQL while saving day {day} ({ex.Message}). Days up to {day - 1} are saved: " +
                "continue with --mode resume once the database is back.", ex);
        }
    }

    private async Task<SemesterSession> StartNewAsync(CancellationToken cancellationToken)
    {
        var seed = options.Value.Seed;
        var random = seed is null ? new SeededRandomSource() : new SeededRandomSource((ulong)seed.Value);
        var rules = ruleProviders(random).GetRules();
        var state = SemesterState.New(options.Value.Strategy, rules, random.State);

        var id = await repository.CreateAsync(state, cancellationToken);
        return Open(id, state, resumed: false);
    }

    private async Task<SemesterSession> ResumeAsync(CancellationToken cancellationToken)
    {
        var id = await repository.FindLatestUnfinishedAsync(cancellationToken)
                 ?? throw new SessionException("There is no unfinished semester to resume. Start one with `--mode new`.");
        var state = await repository.LoadAsync(id, cancellationToken)
                    ?? throw new InvalidOperationException($"Semester {id} disappeared while being resumed.");
        return Open(id, state, resumed: true);
    }

    private static SemesterSession Open(int id, SemesterState state, bool resumed)
    {
        var strategy = StrategyCatalog.Create(state.Strategy)
                       ?? throw new SessionException($"Semester {id} uses an unknown strategy '{state.Strategy}'.");
        var (semester, random) = state.Restore(strategy);
        return new SemesterSession(id, state.Strategy, semester, random, resumed);
    }

    // EF Core may wrap the driver's exception (e.g. into "likely due to a transient failure"), so look inside.
    private static bool IsDatabaseFailure(Exception? ex)
    {
        for (; ex is not null; ex = ex.InnerException)
            if (ex is NpgsqlException)
                return true;
        return false;
    }
}
