using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;
using SkipSim.Contracts;

namespace SkipSim.Teacher;

/// <summary>
///     Publishes records to the durable RabbitMQ queue and waits for the broker's confirmation, so a record that
///     was published won't be lost even if this teacher or the broker restarts afterwards.
/// </summary>
public sealed class RabbitMqHistoryRecordPublisher(IConnection connection) : IHistoryRecordPublisher, IAsyncDisposable
{
    // Persistent: the broker writes the message to disk, so it survives a broker restart (the queue is durable too).
    private static readonly BasicProperties Properties = new() { Persistent = true, ContentType = "application/json" };

    // One channel, opened on first use and reopened after a failure; publishes go through it one at a time.
    private readonly SemaphoreSlim _lock = new(1, 1);
    private IChannel? _channel;

    public async Task PublishAsync(HistoryRecord record, CancellationToken cancellationToken)
    {
        var body = JsonSerializer.SerializeToUtf8Bytes(record, JsonSerializerOptions.Web);

        await _lock.WaitAsync(cancellationToken);
        try
        {
            _channel ??= await OpenChannelAsync(cancellationToken);
            // Mandatory: if the queue somehow isn't there, the broker returns the message instead of dropping it.
            // With confirmation tracking this call completes only when the broker confirmed the message.
            await _channel.BasicPublishAsync(
                exchange: "", routingKey: Queues.HistoryRecords, mandatory: true, Properties, body, cancellationToken);
        }
        catch (Exception ex) when (ex is RabbitMQClientException or IOException)
        {
            await CloseChannelAsync();
            throw new HistoryUnavailableException(ex);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async ValueTask DisposeAsync() => await CloseChannelAsync();

    private async Task<IChannel> OpenChannelAsync(CancellationToken cancellationToken)
    {
        var channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
            cancellationToken);
        // Declared by both sides, so it doesn't matter whether the teacher or History starts first.
        try
        {
            await channel.QueueDeclareAsync(Queues.HistoryRecords, durable: true, exclusive: false, autoDelete: false,
                cancellationToken: cancellationToken);
            return channel;
        }
        catch
        {
            await channel.DisposeAsync();
            throw;
        }
    }

    private async Task CloseChannelAsync()
    {
        if (_channel is null)
            return;

        var channel = _channel;
        _channel = null;
        try
        {
            await channel.DisposeAsync();
        }
        catch (Exception ex) when (ex is RabbitMQClientException or IOException)
        {
            // Already broken: nothing more to clean up.
        }
    }
}
