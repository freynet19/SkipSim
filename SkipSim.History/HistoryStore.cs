using System.Collections.Concurrent;
using SkipSim.Core;

namespace SkipSim.History;

/// <summary>Who was asked when, kept in memory: by semester, day and subject.</summary>
public sealed class HistoryStore
{
    private readonly ConcurrentDictionary<(Guid SemesterId, int Day, Subject Subject), bool> _asked = new();

    public bool? Find(Guid semesterId, int day, Subject subject) =>
        _asked.TryGetValue((semesterId, day, subject), out var asked) ? asked : null;

    /// <summary>
    ///     Records whether the teacher asked. Recording the same answer again is fine (a retried request);
    ///     returns false if a different answer was already recorded, since the past can't change.
    /// </summary>
    public bool TryRecord(Guid semesterId, int day, Subject subject, bool asked) =>
        _asked.GetOrAdd((semesterId, day, subject), asked) == asked;
}
