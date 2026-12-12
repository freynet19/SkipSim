namespace SkipSim.Contracts;

public static class Queues
{
    /// <summary>
    ///     Teachers publish <see cref="HistoryRecord" />s here and History consumes them. The queue is durable and both
    ///     sides declare it the same way, so whichever starts first creates it.
    /// </summary>
    public const string HistoryRecords = "history-records";
}
