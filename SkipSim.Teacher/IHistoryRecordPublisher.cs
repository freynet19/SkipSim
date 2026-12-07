using SkipSim.Contracts;

namespace SkipSim.Teacher;

/// <summary>Hands a record over to History through the queue.</summary>
public interface IHistoryRecordPublisher
{
    /// <summary>
    ///     Completes once the queue has taken responsibility for the record, so it will reach History even if this
    ///     teacher stops right after. Throws <see cref="HistoryUnavailableException" /> if the queue didn't take it.
    /// </summary>
    Task PublishAsync(HistoryRecord record, CancellationToken cancellationToken);
}
