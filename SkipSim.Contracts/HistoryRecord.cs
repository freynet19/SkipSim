using SkipSim.Core;

namespace SkipSim.Contracts;

/// <summary>Teacher → (queue) → History: whether the teacher asked on that day, whether or not the student was there.</summary>
public sealed record HistoryRecord(Guid SemesterId, int Day, Subject Subject, bool Asked);
