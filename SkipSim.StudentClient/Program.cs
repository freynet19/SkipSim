using Microsoft.Extensions.Options;
using SkipSim.Contracts;
using SkipSim.Core;
using SkipSim.Strategies;
using SkipSim.StudentClient;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});
builder.AddServiceDefaults();

builder.Configuration.AddCommandLine(args, new Dictionary<string, string>
{
    ["--strategy"] = $"{StudentOptions.Section}:Strategy",
    ["--interval"] = $"{StudentOptions.Section}:DayInterval"
});

builder.Services.AddOptions<StudentOptions>()
    .Bind(builder.Configuration.GetSection(StudentOptions.Section))
    .Validate(options => StrategyCatalog.Create(options.Strategy) is not null,
        $"Unknown strategy. Available: {string.Join(", ", StrategyCatalog.Names)}.")
    .Validate(options => options.DayInterval > TimeSpan.Zero, "DayInterval must be positive.");

// One named client per teacher service; service discovery turns "http://teacher-physics" into a real address.
foreach (var subject in Subjects.All)
    builder.Services.AddHttpClient(ServiceNames.Teacher(subject),
        http => http.BaseAddress = ServiceNames.Address(ServiceNames.Teacher(subject)));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<TeacherClient>();
builder.Services.AddHostedService<StudentWorker>();

var host = builder.Build();

try
{
    _ = host.Services.GetRequiredService<IOptions<StudentOptions>>().Value;
}
catch (OptionsValidationException ex)
{
    Console.Error.WriteLine($"Invalid configuration: {string.Join(" ", ex.Failures)}");
    return 1;
}

host.Run();
return Environment.ExitCode; // the worker sets 1 on any failure
