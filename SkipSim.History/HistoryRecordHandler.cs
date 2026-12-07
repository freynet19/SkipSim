using SkipSim.Contracts;

namespace SkipSim.History;

/// <summary>What History does with a record taken from the queue, independent of how the queue delivers it.</summary>
public sealed class HistoryRecordHandler(HistoryStore store, ILogger<HistoryRecordHandler> logger)
{
    /// <summary>Stores the record. Returns false for a record that must be dropped rather than retried.</summary>
    public bool Handle(HistoryRecord record)
    {
        if (record.Day < 0 || !Enum.IsDefined(record.Subject))
        {
            logger.LogWarning("Dropped an invalid history record: {Record}", record);
            return false;
        }

        if (!store.TryRecord(record.SemesterId, record.Day, record.Subject, record.Asked))
        {
            // Retrying won't help: the past can't change. Keep the first answer and leave a trace.
            logger.LogWarning("Dropped a record that contradicts the one already stored: {Record}", record);
            return false;
        }

        return true;
    }
}
