using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using SkipSim.Contracts;
using SkipSim.Core;
using SkipSim.Teacher;

namespace SkipSim.ServiceTests.Infrastructure;

/// <summary>
///     A Teacher service hosted in memory with a known rule and scripted randomness, reading from an in-memory
///     History service and writing to it through an in-memory queue.
/// </summary>
public sealed class TeacherApp : WebApplicationFactory<TeacherDesk>
{
    private readonly Subject _subject;
    private readonly Func<TeacherRule> _drawRule;
    private readonly IRandomSource _random;
    private readonly HistoryApp _history;

    public TeacherApp(Subject subject, Func<TeacherRule> drawRule, IRandomSource random, HistoryApp history,
        TimeSpan queueDelay = default)
    {
        _subject = subject;
        _drawRule = drawRule;
        _random = random;
        _history = history;
        Queue = new InMemoryHistoryQueue(history) { Delay = queueDelay };
    }

    public TeacherApp(Subject subject, TeacherRule rule, IRandomSource random, HistoryApp history,
        TimeSpan queueDelay = default)
        : this(subject, () => rule, random, history, queueDelay)
    {
    }

    /// <summary>The queue this teacher publishes to.</summary>
    public InMemoryHistoryQueue Queue { get; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting($"{TeacherOptions.Section}:Subject", _subject.ToString());
        // Service discovery resolves "http://history" from configuration; the in-memory handler ignores the host.
        builder.UseSetting($"services:{ServiceNames.History}:http:0", "http://localhost");
        // The RabbitMQ client wants a connection string, but with the publisher replaced nobody ever connects.
        builder.UseSetting($"ConnectionStrings:{ServiceNames.Messaging}", "amqp://localhost");
        builder.ConfigureServices(services =>
        {
            services.AddSingleton(_drawRule);
            services.AddSingleton(_random);
            services.AddSingleton<IHistoryRecordPublisher>(Queue);
            services.AddHttpClient<HistoryClient>().ConfigurePrimaryHttpMessageHandler(() => _history.Server.CreateHandler());
        });
    }
}
