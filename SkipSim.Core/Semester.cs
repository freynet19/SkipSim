namespace SkipSim.Core;

/// <summary>A semester played one day at a time until the student is expelled or all days are played.</summary>
public sealed class Semester
{
    public const int DefaultDays = 100;

    private readonly Student _student;

    public Semester(ISkipStrategy strategy, Teachers teachers, int days = DefaultDays)
        : this(new Student(strategy, days), teachers)
    {
    }

    /// <summary>Continues a semester that was already played up to <paramref name="history" />.Count days.</summary>
    public Semester(
        ISkipStrategy strategy, Teachers teachers, int days,
        IEnumerable<LessonResult[]> history, int totalPleasure, bool expelled)
        : this(new Student(strategy, days, history, totalPleasure, expelled), teachers)
    {
    }

    private Semester(Student student, Teachers teachers)
    {
        _student = student;
        Teachers = teachers;
    }

    public Teachers Teachers { get; }

    public string StrategyName => _student.StrategyName;

    public IReadOnlyList<LessonResult[]> History => _student.History;

    public int Days => _student.Days;

    public int DaysPlayed => _student.DaysPlayed;

    public int TotalPleasure => _student.TotalPleasure;

    public double AveragePleasurePerDay => _student.AveragePleasurePerDay;

    public bool Expelled => _student.Expelled;

    public bool IsOver => _student.IsOver;

    public DayResult PlayDay()
    {
        var attended = _student.DecideToday();
        var asked = Teachers.AskToday();
        return _student.RecordDay(attended.Select((wasThere, i) => LessonResult.Resolve(wasThere, asked[i])).ToArray());
    }
}
