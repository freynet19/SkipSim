using SkipSim.Contracts;
using SkipSim.Core;
using SkipSim.Teacher;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.AddRabbitMQClient(ServiceNames.Messaging);

builder.Services.AddOptions<TeacherOptions>()
    .Bind(builder.Configuration.GetSection(TeacherOptions.Section))
    .Validate(options => options.Subject is { } subject && Enum.IsDefined(subject),
        "Teacher:Subject is not set to a known subject: which subject does this teacher teach?")
    .ValidateOnStart();

builder.Services.AddSingleton<IRandomSource>(_ => new SeededRandomSource());
builder.Services.AddSingleton<Func<TeacherRule>>(services =>
    new RandomRuleProvider(services.GetRequiredService<IRandomSource>()).CreateRule);
builder.Services.AddSingleton<TeacherDesk>();
builder.Services.AddSingleton<IHistoryRecordPublisher, RabbitMqHistoryRecordPublisher>();
builder.Services.AddHttpClient<HistoryClient>(http => http.BaseAddress = ServiceNames.Address(ServiceNames.History));

var app = builder.Build();
app.MapDefaultEndpoints();

// The student says whether they came; the teacher answers what the student gets to know.
app.MapPost(Routes.LessonTemplate, async (
    Guid semesterId, int day, LessonRequest request, TeacherDesk desk, HistoryClient history,
    CancellationToken cancellationToken) =>
{
    if (day < 0)
        return Results.Problem("Day must not be negative.", statusCode: StatusCodes.Status400BadRequest);

    try
    {
        var lesson = await desk.TeachAsync(semesterId, day, request.Attending, history, cancellationToken);
        return Results.Ok(LessonResponse.From(lesson));
    }
    catch (HistoryGapException ex)
    {
        return Results.Problem(ex.Message, statusCode: StatusCodes.Status409Conflict);
    }
    catch (HistoryUnavailableException ex)
    {
        return Results.Problem(ex.Message, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.Run();
