using RabbitMQ.Client;
using Testcontainers.RabbitMq;

namespace SkipSim.IntegrationTests.Infrastructure;

/// <summary>A throwaway RabbitMQ in Docker, one per test class.</summary>
public sealed class RabbitMqFixture : IAsyncLifetime
{
    private readonly RabbitMqContainer _container = new RabbitMqBuilder("rabbitmq:4").Build();

    public async Task InitializeAsync() => await _container.StartAsync();

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    /// <summary>A new connection, like each service opens its own.</summary>
    public Task<IConnection> ConnectAsync() =>
        new ConnectionFactory { Uri = new Uri(_container.GetConnectionString()) }.CreateConnectionAsync();
}
