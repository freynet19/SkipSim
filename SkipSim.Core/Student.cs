namespace SkipSim.Core;

/// <summary>
///     The student's side of a semester: the strategy, what the student has seen so far and the pleasure collected.
///     Teachers are kept out of it, so the same student plays against local teachers or teacher services over HTTP.
/// </summary>
public sealed class Student
{
    private readonly ISkipStrategy _strategy;
    private readonly List<LessonResult[]> _history;
    private readonly StudentHistory _historyView;

    public Student(ISkipStrategy strategy, int days = Semester.DefaultDays)
        : this(strategy, days, history: [], totalPleasure: 0, expelled: false)
    {
    }

    /// <summary>Continues a semester that was already played up to <paramref name="history" />.Count days.</summary>
    public Student(ISkipStrategy strategy, int days, IEnumerable<LessonResult[]> history, int totalPleasure, bool expelled)
    {
        _strategy = strategy;
        _history = history.ToList();
        _historyView = new StudentHistory(_history);
        Days = days;
        TotalPleasure = totalPleasure;
        Expelled = expelled;
    }

    public string StrategyName => _strategy.Name;

    public IReadOnlyList<LessonResult[]> History => _history;

    public int Days { get; }

    public int DaysPlayed => _history.Count;

    public int TotalPleasure { get; private set; }

    public double AveragePleasurePerDay => DaysPlayed == 0 ? 0 : (double)TotalPleasure / DaysPlayed;

    public bool Expelled { get; private set; }

    public bool IsOver => Expelled || DaysPlayed == Days;

    /// <summary>Which lessons to attend today, decided before any of today's outcomes are known.</summary>
    public bool[] DecideToday()
    {
        EnsureNotOver();
        var day = DaysPlayed;
        var decisions = _strategy.DecideDay(day, _historyView);
        if (decisions.Length != Subjects.Count)
            throw new InvalidOperationException(
                $"Strategy '{_strategy.Name}' returned {decisions.Length} decisions on day {day}, expected {Subjects.Count}.");
        return decisions;
    }

    /// <summary>Takes today's lessons into account: pleasure, expulsion and history.</summary>
    public DayResult RecordDay(LessonResult[] lessons)
    {
        EnsureNotOver();
        if (lessons.Length != Subjects.Count)
            throw new ArgumentException($"Expected {Subjects.Count} lessons, got {lessons.Length}.", nameof(lessons));

        var day = DaysPlayed;
        Expelled = lessons.Any(lesson => lesson.Caught);
        // Getting caught wipes the whole semester's pleasure, not just today's.
        TotalPleasure = Expelled ? 0 : TotalPleasure + DayPleasure(lessons);
        _history.Add(lessons);

        return new DayResult(day, lessons, TotalPleasure);
    }

    private void EnsureNotOver()
    {
        if (IsOver)
            throw new InvalidOperationException("The semester is already over.");
    }

    private static int DayPleasure(LessonResult[] lessons) =>
        lessons.Count(lesson => !lesson.Attended) + 1; // +1 for the pirozhok
}
