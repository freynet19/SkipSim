namespace SkipSim.History;

public sealed class HistoryOptions
{
    public const string Section = "History";

    /// <summary>
    ///     How long a read waits for a record that is still on its way through the queue. Shorter than the callers'
    ///     own HTTP timeout, so they get a clear "not found" instead of a timeout.
    /// </summary>
    public TimeSpan ReadTimeout { get; set; } = TimeSpan.FromSeconds(5);
}
