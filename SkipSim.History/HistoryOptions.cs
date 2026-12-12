namespace SkipSim.History;

public sealed class HistoryOptions
{
    public const string Section = "History";

    /// <summary>
    ///     Maximum wait for one read. If the record is still in transit, the teacher returns 503
    ///     so the student's HTTP client can retry the same lesson.
    /// </summary>
    public TimeSpan ReadTimeout { get; set; } = TimeSpan.FromSeconds(5);
}
