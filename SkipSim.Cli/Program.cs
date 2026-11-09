using System.Text;
using SkipSim.Core;
using SkipSim.Strategies;

namespace SkipSim.Cli;

public static class Program
{
    public static int Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false);

        var strategyArg = args.Length >= 2 && args[0] == "--strategy" ? args[1].ToLowerInvariant() : null;
        var strategy = ResolveStrategy(strategyArg);
        if (strategy is null)
        {
            Console.Error.WriteLine($"Unknown strategy: {strategyArg ?? "(none)"}");
            Console.Error.WriteLine("Usage: SkipSim.Cli --strategy <always-attend|always-skip>");
            return 1;
        }

        Console.WriteLine($"Strategy: {strategy.Name}");
        Console.WriteLine();

        var result = new SemesterEngine().Run(strategy);

        PrintDayTable(result);
        PrintSummary(result);
        return 0;
    }

    private static ISkipStrategy? ResolveStrategy(string? name) => name switch
    {
        "always-attend" => new AlwaysAttendStrategy(),
        "always-skip" => new AlwaysSkipStrategy(),
        _ => null
    };

    private static void PrintDayTable(SemesterResult result)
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

        for (var day = 0; day < result.History.Length; day++)
        {
            sb.AppendLine(Row(
                Right(day + 1, dayWidth),
                result.History[day].Select(lesson => Center(Cell(lesson), lessonWidth)),
                Right(result.TotalPleasureByDay[day], totalWidth)));
            sb.AppendLine(border);
        }

        Console.Write(sb);
    }

    private static string Row(string day, IEnumerable<string> lessons, string total) =>
        $"|{day}|{string.Join("|", lessons)}|{total}|";

    // A = attended, S = skipped; second part: A = asked, - = not asked, X = caught skipping.
    private static string Cell(LessonResult lesson)
    {
        if (lesson.Attended)
            return lesson.WasAsked == true ? "A/A" : "A/-";
        return lesson.Caught ? "S/X" : "S";
    }

    private static void PrintSummary(SemesterResult result)
    {
        const string title = "Semester finished!";
        var lines = new[]
        {
            $"Strategy:          {result.StrategyName}",
            $"Days played:       {result.DaysPlayed}",
            $"Expelled:          {result.Expelled}",
            $"Total pleasure:    {result.TotalPleasure}",
            $"Avg pleasure/day:  {result.AveragePleasurePerDay:F2}"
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
