using Microsoft.Extensions.Options;
using SkipSim.Core;
using SkipSim.Persistence;
using SkipSim.Strategies;
using SkipSim.Worker;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});

builder.Configuration.AddCommandLine(args, new Dictionary<string, string>
{
    ["--mode"] = $"{SimulationOptions.Section}:Mode",
    ["--strategy"] = $"{SimulationOptions.Section}:Strategy",
    ["--interval"] = $"{SimulationOptions.Section}:DayInterval",
    ["--seed"] = $"{SimulationOptions.Section}:Seed"
});

builder.Services.AddOptions<SimulationOptions>()
    .Bind(builder.Configuration.GetSection(SimulationOptions.Section))
    .Validate(options => StrategyCatalog.Create(options.Strategy) is not null,
        $"Unknown strategy. Available: {string.Join(", ", StrategyCatalog.Names)}.")
    .Validate(options => options.DayInterval > TimeSpan.Zero, "DayInterval must be positive.");

var connectionString = builder.Configuration.GetConnectionString("SkipSim")
                       ?? throw new InvalidOperationException("Connection string 'SkipSim' is missing in appsettings.json.");
builder.Services.AddDbContextFactory<SkipSimDbContext>(options => SkipSimDbContext.Configure(options, connectionString));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ISemesterRepository, SemesterRepository>();
builder.Services.AddSingleton<Func<IRandomSource, ITeacherRuleProvider>>(_ => random => new RandomRuleProvider(random));
builder.Services.AddSingleton<SemesterSessions>();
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
return Environment.ExitCode; // the worker sets 1 on any failure
