namespace SkipSim.Core;

/// <summary>A semester played one day at a time until the student is expelled or all days are played.</summary>
public sealed class Semester
{
    public const int DefaultDays = 100;

    private readonly ISkipStrategy _strategy;
    private readonly List<LessonResult[]> _history;
    private readonly StudentHistory _historyView;

    public Semester(ISkipStrategy strategy, Teachers teachers, int days = DefaultDays)
        : this(strategy, teachers, days, history: [], totalPleasure: 0, expelled: false)
    {
    }

    /// <summary>Continues a semester that was already played up to <paramref name="history" />.Count days.</summary>
    public Semester(
        ISkipStrategy strategy, Teachers teachers, int days,
        IEnumerable<LessonResult[]> history, int totalPleasure, bool expelled)
    {
        _strategy = strategy;
        _history = history.ToList();
        _historyView = new StudentHistory(_history);
        Teachers = teachers;
        Days = days;
        TotalPleasure = totalPleasure;
        Expelled = expelled;
    }

    public string StrategyName => _strategy.Name;

    public Teachers Teachers { get; }

    public IReadOnlyList<LessonResult[]> History => _history;

    public int Days { get; }

    public int DaysPlayed => _history.Count;

    public int TotalPleasure { get; private set; }

    public double AveragePleasurePerDay => DaysPlayed == 0 ? 0 : (double)TotalPleasure / DaysPlayed;

    public bool Expelled { get; private set; }

    public bool IsOver => Expelled || DaysPlayed == Days;

    public DayResult PlayDay()
    {
        if (IsOver)
            throw new InvalidOperationException("The semester is already over.");

        var day = DaysPlayed;
        var attended = GetDecisions(day);
        var asked = Teachers.AskToday();
        var lessons = ResolveLessons(attended, asked);

        Expelled = lessons.Any(lesson => lesson.Caught);
        // Getting caught wipes the whole semester's pleasure, not just today's.
        TotalPleasure = Expelled ? 0 : TotalPleasure + DayPleasure(lessons);
        _history.Add(lessons);

        return new DayResult(day, lessons, TotalPleasure);
    }

    private bool[] GetDecisions(int day)
    {
        var decisions = _strategy.DecideDay(day, _historyView);
        if (decisions.Length != Subjects.Count)
            throw new InvalidOperationException(
                $"Strategy '{_strategy.Name}' returned {decisions.Length} decisions on day {day}, expected {Subjects.Count}.");
        return decisions;
    }

    private static LessonResult[] ResolveLessons(bool[] attended, bool[] asked) =>
        attended.Select((wasThere, i) => new LessonResult(
            Attended: wasThere,
            WasAsked: wasThere ? asked[i] : null, // the student only finds out by being there
            Caught: !wasThere && asked[i])).ToArray();

    private static int DayPleasure(LessonResult[] lessons) =>
        lessons.Count(lesson => !lesson.Attended) + 1; // +1 for the pirozhok
}
