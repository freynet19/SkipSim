using System.Collections.Concurrent;
using SkipSim.Core;

namespace SkipSim.History;

/// <summary>
///     Who was asked when, kept in memory by semester, day and subject. Records arrive asynchronously from the queue,
///     so a reader can wait for a record that hasn't arrived yet.
/// </summary>
public sealed class HistoryStore
{
    // One slot per key, created by whichever comes first: the record, or a reader waiting for it.
    private readonly ConcurrentDictionary<(Guid SemesterId, int Day, Subject Subject), TaskCompletionSource<bool>> _slots = new();

    /// <summary>The record, as soon as it arrives; null if it doesn't arrive within <paramref name="timeout" />.</summary>
    public async Task<bool?> WaitForAsync(
        Guid semesterId, int day, Subject subject, TimeSpan timeout, CancellationToken cancellationToken)
    {
        try
        {
            return await Slot(semesterId, day, subject).Task.WaitAsync(timeout, cancellationToken);
        }
        catch (TimeoutException)
        {
            return null;
        }
    }

    /// <summary>
    ///     Records whether the teacher asked and wakes up whoever waits for it. Recording the same answer again is fine
    ///     (a redelivered message); returns false if a different answer was already recorded, since the past can't change.
    /// </summary>
    public bool TryRecord(Guid semesterId, int day, Subject subject, bool asked)
    {
        var slot = Slot(semesterId, day, subject);
        return slot.TrySetResult(asked) || slot.Task.Result == asked;
    }

    // Continuations run asynchronously, so recording never runs a waiting reader's code on the recording thread.
    private TaskCompletionSource<bool> Slot(Guid semesterId, int day, Subject subject) =>
        _slots.GetOrAdd((semesterId, day, subject), _ => new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously));
}
