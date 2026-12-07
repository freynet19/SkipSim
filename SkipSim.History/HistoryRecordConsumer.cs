using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using SkipSim.Contracts;

namespace SkipSim.History;

/// <summary>
///     Takes history records from the RabbitMQ queue. A message is acknowledged only after the record is stored,
///     so if History stops halfway the broker delivers it again; storing the same record twice is harmless.
/// </summary>
public sealed class HistoryRecordConsumer(
    IConnection connection,
    HistoryRecordHandler handler,
    ILogger<HistoryRecordConsumer> logger) : BackgroundService
{
    private static readonly JsonSerializerOptions RecordJson = new(JsonSerializerDefaults.Web)
    {
        RespectRequiredConstructorParameters = true
    };

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(Queues.HistoryRecords, durable: true, exclusive: false, autoDelete: false,
            cancellationToken: stoppingToken);
        // Process one delivery at a time; the next one can wait in the broker.
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, stoppingToken);

        var consumerFailed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            try
            {
                if (TryRead(delivery.Body.Span) is { } record)
                    handler.Handle(record);
                else
                    logger.LogWarning("Dropped a message that isn't a history record");

                await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
            }
            catch (Exception ex)
            {
                // Fail the worker so its channel closes and outstanding deliveries can be redelivered.
                consumerFailed.TrySetException(ex);
            }
        };
        await channel.BasicConsumeAsync(Queues.HistoryRecords, autoAck: false, consumer, stoppingToken);

        await consumerFailed.Task.WaitAsync(stoppingToken);
    }

    private static HistoryRecord? TryRead(ReadOnlySpan<byte> body)
    {
        try
        {
            return JsonSerializer.Deserialize<HistoryRecord>(body, RecordJson);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
