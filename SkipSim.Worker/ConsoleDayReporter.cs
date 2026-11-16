using SkipSim.Core;

namespace SkipSim.Worker;

public sealed class ConsoleDayReporter : IDayReporter
{
    public void ReportStart(Semester semester, TimeSpan dayInterval)
    {
        Console.WriteLine($"Strategy: {semester.StrategyName}, {semester.Days} days, a new day every {dayInterval.TotalSeconds:0.##} s.");
        Console.WriteLine("Press any key to stop.");
        Console.WriteLine();
    }

    public void ReportDay(Semester semester, DayResult day)
    {
        var lessons = string.Join(" ", day.Lessons.Select(lesson => lesson.Code.PadRight(3)));
        Console.WriteLine(
            $"Day {day.Day + 1,3} | {lessons} | total {day.TotalPleasure,4} | avg {semester.AveragePleasurePerDay,5:F2}/day");
    }

    public void ReportFinished(Semester semester)
    {
        Console.WriteLine();
        Console.WriteLine(semester switch
        {
            { Expelled: true } => $"Expelled on day {semester.DaysPlayed}: all pleasure is lost.",
            { IsOver: true } => $"Semester complete: all {semester.Days} days played.",
            _ => $"Stopped by user after {semester.DaysPlayed} day(s)."
        });
        Console.WriteLine($"Total pleasure: {semester.TotalPleasure}, average {semester.AveragePleasurePerDay:F2}/day.");
    }
}
