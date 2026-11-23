using SkipSim.Core;

namespace SkipSim.Persistence;

public interface ISemesterRepository
{
    /// <summary>Applies pending migrations, creating the tables on first run.</summary>
    Task PrepareDatabaseAsync(CancellationToken cancellationToken = default);

    /// <summary>Saves a new semester with its teacher rules and returns its id.</summary>
    Task<int> CreateAsync(SemesterState state, CancellationToken cancellationToken = default);

    /// <summary>Saves the day just played (the last one in the history) and the progress after it, atomically.</summary>
    Task SaveDayAsync(int semesterId, SemesterState state, CancellationToken cancellationToken = default);

    Task<SemesterState?> LoadAsync(int semesterId, CancellationToken cancellationToken = default);

    /// <summary>The most recently played semester that is neither expelled nor complete.</summary>
    Task<int?> FindLatestUnfinishedAsync(CancellationToken cancellationToken = default);
}
