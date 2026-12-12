namespace SkipSim.Teacher;

/// <summary>The teacher's decision couldn't be handed over to the queue, so History won't learn about it.</summary>
public sealed class HistoryUnavailableException(Exception innerException)
    : Exception("The history queue didn't accept the record: " + innerException.Message, innerException);
