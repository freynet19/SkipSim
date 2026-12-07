using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using SkipSim.Contracts;
using SkipSim.Core;
using SkipSim.History;

namespace SkipSim.ServiceTests.Infrastructure;

/// <summary>
///     The History service, hosted in memory: no port, no other process, no broker. Records are fed to its handler
///     directly (see <see cref="InMemoryHistoryQueue" />) instead of coming from RabbitMQ.
/// </summary>
public sealed class HistoryApp(TimeSpan? readTimeout = null) : WebApplicationFactory<HistoryStore>
{
    public HistoryStore Store => Services.GetRequiredService<HistoryStore>();

    public HistoryRecordHandler Handler => Services.GetRequiredService<HistoryRecordHandler>();

    /// <summary>Waits for a record to arrive, like a reader does; null if it doesn't arrive in a couple of seconds.</summary>
    public Task<bool?> WaitForAsync(Guid semesterId, int day, Subject subject) =>
        Store.WaitForAsync(semesterId, day, subject, TimeSpan.FromSeconds(2), CancellationToken.None);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        if (readTimeout is { } timeout)
            builder.UseSetting($"{HistoryOptions.Section}:{nameof(HistoryOptions.ReadTimeout)}", timeout.ToString());
        // The RabbitMQ client wants a connection string, but with the consumer gone nobody ever connects.
        builder.UseSetting($"ConnectionStrings:{ServiceNames.Messaging}", "amqp://localhost");
        builder.ConfigureServices(services =>
        {
            var consumer = services.Single(service => service.ImplementationType == typeof(HistoryRecordConsumer));
            services.Remove(consumer);
        });
    }
}
