using Microsoft.Extensions.Options;
using SkipSim.Core;
using SkipSim.Strategies;

namespace SkipSim.StudentClient;

/// <summary>Plays one semester against the teacher services, one day per interval, and prints each day.</summary>
public sealed class StudentWorker(
    TeacherClient teachers,
    TimeProvider timeProvider,
    IOptions<StudentOptions> options,
    IHostApplicationLifetime lifetime) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await RunAsync(stoppingToken);
        }
        catch (TeacherException ex)
        {
            Console.Error.WriteLine(ex.Message);
            Environment.ExitCode = 1;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Environment.ExitCode = 1; // a bug: let the host log it, but don't exit with "success"
            throw;
        }
        finally
        {
            lifetime.StopApplication();
        }
    }

    private async Task RunAsync(CancellationToken stoppingToken)
    {
        var strategy = StrategyCatalog.Create(options.Value.Strategy)!;
        var semester = new RemoteSemester(new Student(strategy), teachers);
        var interval = options.Value.DayInterval;

        Console.WriteLine($"Semester {semester.Id} started.");
        Console.WriteLine($"Strategy: {strategy.Name}, {semester.Student.Days} days, a new day every {interval.TotalSeconds:0.##} s.");
        Console.WriteLine();

        using var timer = new PeriodicTimer(interval, timeProvider);
        try
        {
            do
            {
                PrintDay(semester.Student, await semester.PlayDayAsync(stoppingToken));
            } while (!semester.Student.IsOver && await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // Stopped from outside (Ctrl+C or the Aspire dashboard) — still report where the semester ended.
        }

        PrintFinished(semester.Student);
    }

    private static void PrintDay(Student student, DayResult day)
    {
        var lessons = string.Join(" ", day.Lessons.Select(lesson => lesson.Code.PadRight(3)));
        Console.WriteLine(
            $"Day {day.Day + 1,3} | {lessons} | total {day.TotalPleasure,4} | avg {student.AveragePleasurePerDay,5:F2}/day");
    }

    private static void PrintFinished(Student student)
    {
        Console.WriteLine();
        Console.WriteLine(student switch
        {
            { Expelled: true } => $"Expelled on day {student.DaysPlayed}: all pleasure is lost.",
            { IsOver: true } => $"Semester complete: all {student.Days} days played.",
            _ => $"Stopped after {student.DaysPlayed} day(s)."
        });
        Console.WriteLine($"Total pleasure: {student.TotalPleasure}, average {student.AveragePleasurePerDay:F2}/day.");
    }
}
