using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using SkipSim.History;

namespace SkipSim.ServiceTests.Infrastructure;

/// <summary>The History service, hosted in memory: no port, no other process.</summary>
public sealed class HistoryApp : WebApplicationFactory<HistoryStore>
{
    public HistoryStore Store => Services.GetRequiredService<HistoryStore>();
}
