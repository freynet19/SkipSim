using System.Text;
using SkipSim.Core;
using SkipSim.Strategies;

namespace SkipSim.Cli;

public static class Program
{
    private static readonly int SubjectCount = Enum.GetValues<Subject>().Length;

    private static readonly string[] SubjectShortNames =
    [
        "Calculus", "LinearAl", "Discrete", "Program", "Physics", "English"
    ];

    static Program()
    {
        if (SubjectShortNames.Length != SubjectCount)
            throw new InvalidOperationException(
                $"SubjectShortNames has {SubjectShortNames.Length} entries, but the Subject enum has {SubjectCount} values.");
    }

    public static void Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false);

        string? strategyArg = null;
        if (args.Length >= 2 && args[0] == "--strategy") strategyArg = args[1].ToLowerInvariant();

        ISkipStrategy strategy;
        try
        {
            strategy = ResolveStrategy(strategyArg);
        }
        catch (ArgumentException ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
            Console.WriteLine("Available strategies: always-attend, always-skip");
            Environment.Exit(1);
            return;
        }

        Console.WriteLine($"Strategy: {strategy.Name}");
        Console.WriteLine();

        var engine = new SemesterEngine();
        var result = engine.Run(strategy);

        PrintDayTable(result);
        PrintSummary(result);
    }

    private static ISkipStrategy ResolveStrategy(string? strategyArg)
    {
        if (strategyArg == null)
        {
            Console.WriteLine("Available strategies:");
            Console.WriteLine("  1. AlwaysAttend  - always attend classes");
            Console.WriteLine("  2. AlwaysSkip    - always skip classes");
            Console.Write("Choose (1-2) or type a name: ");

            var input = Console.ReadLine()?.Trim().ToLowerInvariant();

            return input switch
            {
                "1" or "alwaysattend" => new AlwaysAttendStrategy(),
                "2" or "alwaysskip" => new AlwaysSkipStrategy(),
                _ => throw new ArgumentException($"Unknown strategy: {input}")
            };
        }

        return strategyArg switch
        {
            "always-attend" or "alwaysattend" => new AlwaysAttendStrategy(),
            "always-skip" or "alwaysskip" => new AlwaysSkipStrategy(),
            _ => throw new ArgumentException($"Unknown strategy: {strategyArg}")
        };
    }

    private static void PrintDayTable(SemesterResult result)
    {
        const int dayWidth = 5;
        const int cellWidth = 8;
        const int totalWidth = 13;
        const string vsep = "|";

        // Each row: |<Day>|<subject1>|...|<subject6>|<Total>|
        // 8 fields => 9 vertical separators. The border must match the row length.
        var colWidths = dayWidth + SubjectCount * cellWidth + totalWidth;
        var border = $"+{new string('-', colWidths + 7)}+";

        var sb = new StringBuilder();
        sb.AppendLine(border);

        sb.Append(vsep);
        sb.Append(Center("Day", dayWidth));
        sb.Append(vsep);
        for (var i = 0; i < SubjectCount; i++)
        {
            sb.Append(Center(SubjectShortNames[i], cellWidth));
            sb.Append(vsep);
        }

        sb.Append(Center("Total", totalWidth));
        sb.Append(vsep);
        sb.AppendLine();
        sb.AppendLine(border);

        var runningTotal = 0;

        for (var day = 0; day < result.History.Length; day++)
        {
            var dayResults = result.History[day];

            sb.Append(vsep);
            sb.Append(Right(day + 1, dayWidth));
            sb.Append(vsep);

            var expelledToday = false;
            for (var s = 0; s < dayResults.Length; s++)
            {
                var cr = dayResults[s];
                string cell;

                if (cr.Attended)
                    cell = cr.WasAsked == true ? "A/A" : "A/-";
                else
                    cell = cr.Expelled ? "S/X" : "S";

                if (cr.Expelled)
                    expelledToday = true;

                sb.Append(Center(cell, cellWidth));
                sb.Append(vsep);
            }

            // Expulsion wipes all accumulated pleasure for the semester — the Total column must reflect that.
            runningTotal = expelledToday ? 0 : runningTotal + result.DayPleasures[day];

            sb.Append(Right(runningTotal, totalWidth));
            sb.Append(vsep);
            sb.AppendLine();

            if (day < result.History.Length - 1) sb.AppendLine(border);
        }

        sb.AppendLine(border);
        Console.WriteLine(sb.ToString());
    }

    private static void PrintSummary(SemesterResult result)
    {
        const string title = "Semester finished!";
        var lines = new[]
        {
            $"Strategy:          {result.StrategyName}",
            $"Days survived:     {result.DaysSurvived}",
            $"Expelled:          {result.Expelled}",
            $"Total pleasure:    {result.TotalPleasure}",
            $"Avg pleasure/day:  {result.AveragePleasurePerDay:F2}"
        };

        var contentWidth = title.Length;
        foreach (var line in lines)
            contentWidth = Math.Max(contentWidth, line.Length);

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
        var rightPad = width - text.Length - pad;
        return new string(' ', pad) + text + new string(' ', rightPad);
    }

    private static string Right(int value, int width)
    {
        return value.ToString().PadLeft(width);
    }
}