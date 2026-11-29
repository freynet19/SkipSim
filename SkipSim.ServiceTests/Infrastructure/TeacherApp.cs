using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using SkipSim.Contracts;
using SkipSim.Core;
using SkipSim.Teacher;

namespace SkipSim.ServiceTests.Infrastructure;

/// <summary>
///     A Teacher service hosted in memory with a known rule and scripted randomness,
///     talking to an in-memory History service.
/// </summary>
public sealed class TeacherApp(Subject subject, Func<TeacherRule> drawRule, IRandomSource random, HistoryApp history)
    : WebApplicationFactory<TeacherDesk>
{
    public TeacherApp(Subject subject, TeacherRule rule, IRandomSource random, HistoryApp history)
        : this(subject, () => rule, random, history)
    {
    }

    /// <summary>Wraps the connection to History, e.g. to make it fail.</summary>
    public Func<HttpMessageHandler, DelegatingHandler>? HistoryConnection { get; init; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting($"{TeacherOptions.Section}:Subject", subject.ToString());
        // Service discovery resolves "http://history" from configuration; the in-memory handler ignores the host.
        builder.UseSetting($"services:{ServiceNames.History}:http:0", "http://localhost");
        builder.ConfigureServices(services =>
        {
            services.AddSingleton(drawRule);
            services.AddSingleton(random);
            services.AddHttpClient<HistoryClient>().ConfigurePrimaryHttpMessageHandler(() =>
                HistoryConnection?.Invoke(history.Server.CreateHandler()) ?? history.Server.CreateHandler());
        });
    }
}
