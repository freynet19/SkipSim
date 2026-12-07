using System.Collections.Concurrent;
using SkipSim.Contracts;
using SkipSim.Teacher;

namespace SkipSim.ServiceTests.Infrastructure;

/// <summary>
///     Stands in for RabbitMQ between a teacher and History: a published record reaches History's handler
///     asynchronously, after <see cref="Delay" />, like a message going through a real queue.
/// </summary>
public sealed class InMemoryHistoryQueue(HistoryApp history) : IHistoryRecordPublisher
{
    private bool _failNext;

    /// <summary>How long a record takes to reach History.</summary>
    public TimeSpan Delay { get; init; } = TimeSpan.Zero;

    /// <summary>Every record the queue accepted, in order.</summary>
    public ConcurrentQueue<HistoryRecord> Published { get; } = new();

    /// <summary>The next publish fails as if the broker were down.</summary>
    public void FailNextPublish() => _failNext = true;

    public Task PublishAsync(HistoryRecord record, CancellationToken cancellationToken)
    {
        if (_failNext)
        {
            _failNext = false;
            throw new HistoryUnavailableException(new IOException("The broker is down (simulated)."));
        }

        Published.Enqueue(record);
        var handler = history.Handler;
        _ = Task.Run(async () =>
        {
            await Task.Delay(Delay);
            handler.Handle(record);
        });
        return Task.CompletedTask;
    }
}
