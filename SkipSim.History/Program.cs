using Microsoft.Extensions.Options;
using SkipSim.Contracts;
using SkipSim.Core;
using SkipSim.History;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.AddRabbitMQClient(ServiceNames.Messaging);

builder.Services.AddOptions<HistoryOptions>()
    .Bind(builder.Configuration.GetSection(HistoryOptions.Section))
    .Validate(options => options.ReadTimeout > TimeSpan.Zero, "History:ReadTimeout must be positive.")
    .ValidateOnStart();
builder.Services.AddSingleton<HistoryStore>();
builder.Services.AddSingleton<HistoryRecordHandler>();
builder.Services.AddHostedService<HistoryRecordConsumer>(); // the only way in: records come through the queue

var app = builder.Build();
app.MapDefaultEndpoints();

// "What happened on day d for subject X" — teachers ask it about yesterday. The record may still be on its way
// through the queue, so the read waits for it a little before answering "not found".
app.MapGet(Routes.AskedTemplate, async (
    Guid semesterId, int day, Subject subject, HistoryStore store, IOptions<HistoryOptions> options,
    CancellationToken cancellationToken) =>
{
    if (day < 0)
        return Results.Problem("Day must not be negative.", statusCode: StatusCodes.Status400BadRequest);
    // The route binder also accepts numbers for an enum ("/subjects/99"), so check the subject really exists.
    if (!Enum.IsDefined(subject))
        return Results.Problem($"Unknown subject {subject}.", statusCode: StatusCodes.Status400BadRequest);

    var timeout = options.Value.ReadTimeout;
    return await store.WaitForAsync(semesterId, day, subject, timeout, cancellationToken) is { } asked
        ? Results.Ok(new HistoryRecord(semesterId, day, subject, asked))
        : Results.Problem($"Nothing arrived for {subject} on day {day} of semester {semesterId} within {timeout.TotalSeconds:0.#} s.",
            statusCode: StatusCodes.Status404NotFound);
});

app.Run();
