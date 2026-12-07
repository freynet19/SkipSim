using Microsoft.Extensions.Logging.Abstractions;
using RabbitMQ.Client;
using SkipSim.Contracts;
using SkipSim.Core;
using SkipSim.History;
using SkipSim.IntegrationTests.Infrastructure;
using SkipSim.Teacher;

namespace SkipSim.IntegrationTests;

/// <summary>The teacher's publisher and History's consumer, talking through a real RabbitMQ.</summary>
public class HistoryQueueTests(RabbitMqFixture broker) : IClassFixture<RabbitMqFixture>
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private readonly Guid _semester = Guid.NewGuid();

    [Fact]
    public async Task PublishedRecord_ReachesHistory()
    {
        await using var teacherConnection = await broker.ConnectAsync();
        await using var publisher = new RabbitMqHistoryRecordPublisher(teacherConnection);
        await using var history = await HistoryNode.StartAsync(broker);

        await publisher.PublishAsync(new HistoryRecord(_semester, 0, Subject.Physics, true), CancellationToken.None);
        await publisher.PublishAsync(new HistoryRecord(_semester, 1, Subject.Physics, false), CancellationToken.None);

        Assert.True(await history.Store.WaitForAsync(_semester, 0, Subject.Physics, Patience, CancellationToken.None));
        Assert.False(await history.Store.WaitForAsync(_semester, 1, Subject.Physics, Patience, CancellationToken.None));
    }

    [Fact]
    public async Task MissingAskedField_DoesNotRecordFalse()
    {
        await using var connection = await broker.ConnectAsync();
        await using var channel = await connection.CreateChannelAsync();
        await channel.QueueDeclareAsync(Queues.HistoryRecords, durable: true, exclusive: false, autoDelete: false);
        var incomplete = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(
            new { semesterId = _semester, day = 0, subject = Subject.Physics });
        await channel.BasicPublishAsync("", Queues.HistoryRecords, incomplete);
        var complete = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(
            new HistoryRecord(_semester, 0, Subject.Physics, true));
        await channel.BasicPublishAsync("", Queues.HistoryRecords, complete);

        await using var history = await HistoryNode.StartAsync(broker);
        Assert.True(await history.Store.WaitForAsync(_semester, 0, Subject.Physics, Patience, CancellationToken.None));
    }

    [Fact]
    public async Task RecordPublishedWhileHistoryIsDown_ArrivesOnceItStarts()
    {
        await using var teacherConnection = await broker.ConnectAsync();
        await using var publisher = new RabbitMqHistoryRecordPublisher(teacherConnection);

        await publisher.PublishAsync(new HistoryRecord(_semester, 0, Subject.English, true), CancellationToken.None);
        await using var history = await HistoryNode.StartAsync(broker);

        Assert.True(await history.Store.WaitForAsync(_semester, 0, Subject.English, Patience, CancellationToken.None));
    }

    [Fact]
    public async Task RecordTakenButNotAcknowledged_IsDeliveredAgain()
    {
        var record = new HistoryRecord(_semester, 0, Subject.Calculus, true);
        await using var teacherConnection = await broker.ConnectAsync();
        await using var publisher = new RabbitMqHistoryRecordPublisher(teacherConnection);
        await using (var crashing = await broker.ConnectAsync())
        {
            await using var channel = await crashing.CreateChannelAsync();
            // Start from an empty queue, so the message taken below is surely this test's record.
            await channel.QueueDeclareAsync(Queues.HistoryRecords, durable: true, exclusive: false, autoDelete: false);
            await channel.QueuePurgeAsync(Queues.HistoryRecords);
            await publisher.PublishAsync(record, CancellationToken.None);

            // A History that takes the message and crashes before storing it: it never acknowledges.
            var taken = await channel.BasicGetAsync(Queues.HistoryRecords, autoAck: false);
            Assert.NotNull(taken);
        }

        await using var history = await HistoryNode.StartAsync(broker);

        Assert.True(await history.Store.WaitForAsync(_semester, 0, Subject.Calculus, Patience, CancellationToken.None));
    }

    [Fact]
    public async Task PublishingWithoutABroker_IsAClearError()
    {
        await using var connection = await broker.ConnectAsync();
        await using var publisher = new RabbitMqHistoryRecordPublisher(connection);
        await connection.CloseAsync(); // the connection to the broker is gone

        await Assert.ThrowsAsync<HistoryUnavailableException>(() =>
            publisher.PublishAsync(new HistoryRecord(_semester, 0, Subject.Physics, true), CancellationToken.None));
    }

    /// <summary>History's queue side: its store, fed by its consumer over its own connection.</summary>
    private sealed class HistoryNode : IAsyncDisposable
    {
        private readonly IConnection _connection;
        private readonly HistoryRecordConsumer _consumer;

        private HistoryNode(IConnection connection)
        {
            _connection = connection;
            var handler = new HistoryRecordHandler(Store, NullLogger<HistoryRecordHandler>.Instance);
            _consumer = new HistoryRecordConsumer(connection, handler, NullLogger<HistoryRecordConsumer>.Instance);
        }

        public HistoryStore Store { get; } = new();

        public static async Task<HistoryNode> StartAsync(RabbitMqFixture broker)
        {
            var node = new HistoryNode(await broker.ConnectAsync());
            await node._consumer.StartAsync(CancellationToken.None);
            return node;
        }

        public async ValueTask DisposeAsync()
        {
            await _consumer.StopAsync(CancellationToken.None);
            _consumer.Dispose();
            await _connection.DisposeAsync();
        }
    }
}
