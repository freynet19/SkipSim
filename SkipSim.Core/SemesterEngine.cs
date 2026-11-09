namespace SkipSim.Core;

public class SemesterEngine
{
    private readonly SemesterConfig _config;
    private readonly Random _rng;
    private readonly ITeacherRuleProvider _ruleProvider;

    public SemesterEngine(SemesterConfig? config = null, ITeacherRuleProvider? ruleProvider = null, Random? rng = null)
    {
        _config = config ?? new SemesterConfig();
        _rng = rng ?? new Random();
        _ruleProvider = ruleProvider ?? new RandomRuleProvider(_rng);
    }

    public SemesterResult Run(ISkipStrategy strategy)
    {
        var rules = _ruleProvider.GetRules(); // indexed by Subject
        var history = new List<LessonResult[]>();
        var historyView = new StudentHistory(history);
        var totalPleasureByDay = new List<int>();
        var askedYesterday = new bool[Subjects.Count]; // first day: nobody was asked "yesterday"
        var totalPleasure = 0;
        var expelled = false;

        for (var day = 0; day < _config.Days && !expelled; day++)
        {
            var attended = GetDecisions(strategy, day, historyView);
            var asked = AskStudent(rules, askedYesterday);
            var lessons = ResolveLessons(attended, asked);

            expelled = lessons.Any(lesson => lesson.Caught);
            // Getting caught wipes the whole semester's pleasure, not just today's.
            totalPleasure = expelled ? 0 : totalPleasure + DayPleasure(lessons);

            history.Add(lessons);
            totalPleasureByDay.Add(totalPleasure);
            askedYesterday = asked;
        }

        var daysPlayed = history.Count;
        return new SemesterResult(
            strategy.Name,
            totalPleasure,
            (double)totalPleasure / daysPlayed,
            daysPlayed,
            expelled,
            history.ToArray(),
            totalPleasureByDay.ToArray());
    }

    private static bool[] GetDecisions(ISkipStrategy strategy, int day, IReadOnlyStudentHistory history)
    {
        var decisions = strategy.DecideDay(day, history);
        if (decisions.Length != Subjects.Count)
            throw new InvalidOperationException(
                $"Strategy '{strategy.Name}' returned {decisions.Length} decisions on day {day}, expected {Subjects.Count}.");
        return decisions;
    }

    // Teachers decide regardless of attendance — that's the only way a skip can get caught.
    private bool[] AskStudent(TeacherRule[] rules, bool[] askedYesterday) =>
        rules.Select(rule => rule.ShouldAsk(askedYesterday, _rng)).ToArray();

    private static LessonResult[] ResolveLessons(bool[] attended, bool[] asked) =>
        attended.Select((wasThere, i) => new LessonResult(
            Attended: wasThere,
            WasAsked: wasThere ? asked[i] : null, // the student only finds out by being there
            Caught: !wasThere && asked[i])).ToArray();

    private static int DayPleasure(LessonResult[] lessons) =>
        lessons.Count(lesson => !lesson.Attended) + 1; // +1 for the pirozhok
}
