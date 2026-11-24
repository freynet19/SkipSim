using System.Text;
using SkipSim.Core;
using SkipSim.Strategies;

namespace SkipSim.Cli;

public static class Program
{
    public static int Main(string[] args)
    {
        var strategyArg = args.Length >= 2 && args[0] == "--strategy" ? args[1] : null;
        var strategy = StrategyCatalog.Create(strategyArg);
        if (strategy is null)
        {
            Console.Error.WriteLine($"Unknown strategy: {strategyArg ?? "(none)"}");
            Console.Error.WriteLine($"Usage: SkipSim.Cli --strategy <{string.Join("|", StrategyCatalog.Names)}>");
            return 1;
        }

        Console.WriteLine($"Strategy: {strategy.Name}");
        Console.WriteLine();

        var random = new SystemRandomSource();
        var semester = new Semester(strategy, new Teachers(new RandomRuleProvider(random).GetRules(), random));
        var days = new List<DayResult>();
        while (!semester.IsOver)
            days.Add(semester.PlayDay());

        PrintDayTable(days);
        PrintSummary(semester);
        return 0;
    }

    private static void PrintDayTable(IEnumerable<DayResult> days)
    {
        const int dayWidth = 5;
        const int lessonWidth = 8;
        const int totalWidth = 13;

        var header = Row(
            Center("Day", dayWidth),
            Subjects.All.Select(subject => Center(subject.ToString(), lessonWidth)),
            Center("Total", totalWidth));
        var border = $"+{new string('-', header.Length - 2)}+";

        var sb = new StringBuilder();
        sb.AppendLine(border).AppendLine(header).AppendLine(border);

        foreach (var day in days)
        {
            sb.AppendLine(Row(
                Right(day.Day + 1, dayWidth),
                day.Lessons.Select(lesson => Center(lesson.Code, lessonWidth)),
                Right(day.TotalPleasure, totalWidth)));
            sb.AppendLine(border);
        }

        Console.Write(sb);
    }

    private static string Row(string day, IEnumerable<string> lessons, string total) =>
        $"|{day}|{string.Join("|", lessons)}|{total}|";

    private static void PrintSummary(Semester semester)
    {
        const string title = "Semester finished!";
        var lines = new[]
        {
            $"Strategy:          {semester.StrategyName}",
            $"Days played:       {semester.DaysPlayed}",
            $"Expelled:          {semester.Expelled}",
            $"Total pleasure:    {semester.TotalPleasure}",
            $"Avg pleasure/day:  {semester.AveragePleasurePerDay:F2}"
        };

        var contentWidth = lines.Append(title).Max(line => line.Length);
        var border = $"+{new string('=', contentWidth + 2)}+";

        Console.WriteLine();
        Console.WriteLine(border);
        Console.WriteLine($"| {title.PadRight(contentWidth)} |");
        Console.WriteLine(border);
        foreach (var line in lines)
            Console.WriteLine($"| {line.PadRight(contentWidth)} |");
        Console.WriteLine(border);
    }

    private static string Center(string text, int width)
    {
        if (text.Length >= width) return text[..width];
        var pad = (width - text.Length) / 2;
        return new string(' ', pad) + text + new string(' ', width - text.Length - pad);
    }

    private static string Right(int value, int width) => value.ToString().PadLeft(width);
}
