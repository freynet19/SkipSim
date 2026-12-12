using SkipSim.Contracts;
using SkipSim.Core;
using SkipSim.History;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddSingleton<HistoryStore>();

var app = builder.Build();
app.MapDefaultEndpoints();

// "What happened on day d for subject X" — teachers ask it about yesterday.
app.MapGet(Routes.AskedTemplate, (Guid semesterId, int day, Subject subject, HistoryStore store) =>
{
    if (Invalid(day, subject) is { } invalid)
        return invalid;

    return store.Find(semesterId, day, subject) is { } asked
        ? Results.Ok(new AskedRecord(asked))
        : Results.Problem($"Nothing is recorded for {subject} on day {day} of semester {semesterId}.",
            statusCode: StatusCodes.Status404NotFound);
});

app.MapPut(Routes.AskedTemplate, (Guid semesterId, int day, Subject subject, AskedRecord record, HistoryStore store) =>
{
    if (Invalid(day, subject) is { } invalid)
        return invalid;

    return store.TryRecord(semesterId, day, subject, record.Asked)
        ? Results.NoContent()
        : Results.Problem($"A different answer is already recorded for {subject} on day {day}.",
            statusCode: StatusCodes.Status409Conflict);
});

app.Run();

// The route binder also accepts numbers for an enum ("/subjects/99"), so check the subject really exists.
static IResult? Invalid(int day, Subject subject) =>
    day < 0 ? Results.Problem("Day must not be negative.", statusCode: StatusCodes.Status400BadRequest)
    : !Enum.IsDefined(subject) ? Results.Problem($"Unknown subject {subject}.", statusCode: StatusCodes.Status400BadRequest)
    : null;
