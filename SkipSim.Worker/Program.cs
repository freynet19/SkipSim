using Microsoft.Extensions.Options;
using SkipSim.Core;
using SkipSim.Strategies;
using SkipSim.Worker;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});

builder.Configuration.AddCommandLine(args, new Dictionary<string, string>
{
    ["--strategy"] = $"{SimulationOptions.Section}:Strategy",
    ["--interval"] = $"{SimulationOptions.Section}:DayInterval",
    ["--seed"] = $"{SimulationOptions.Section}:Seed"
});

builder.Services.AddOptions<SimulationOptions>()
    .Bind(builder.Configuration.GetSection(SimulationOptions.Section))
    .Validate(options => StrategyCatalog.Create(options.Strategy) is not null,
        $"Unknown strategy. Available: {string.Join(", ", StrategyCatalog.Names)}.")
    .Validate(options => options.DayInterval > TimeSpan.Zero, "DayInterval must be positive.");

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IRandomSource>(services =>
{
    var seed = services.GetRequiredService<IOptions<SimulationOptions>>().Value.Seed;
    return new SystemRandomSource(seed is null ? new Random() : new Random(seed.Value));
});
builder.Services.AddSingleton<ITeacherRuleProvider, RandomRuleProvider>();
builder.Services.AddSingleton(services => new Teachers(
    services.GetRequiredService<ITeacherRuleProvider>().GetRules(),
    services.GetRequiredService<IRandomSource>()));
builder.Services.AddSingleton(services =>
    StrategyCatalog.Create(services.GetRequiredService<IOptions<SimulationOptions>>().Value.Strategy)!);
builder.Services.AddSingleton<Semester>();
builder.Services.AddSingleton<IDayReporter, ConsoleDayReporter>();

builder.Services.AddHostedService<SimulationWorker>();
builder.Services.AddHostedService<KeyPressWatcher>();

var host = builder.Build();

// Validate before starting, otherwise the host logs a full stack trace while resolving the services.
try
{
    _ = host.Services.GetRequiredService<IOptions<SimulationOptions>>().Value;
}
catch (OptionsValidationException ex)
{
    Console.Error.WriteLine($"Invalid configuration: {string.Join(" ", ex.Failures)}");
    return 1;
}

host.Run();
return 0;
