namespace SkipSim.Core;

/// <summary>The six teachers of a semester: their hidden rules plus who was asked yesterday.</summary>
public sealed class Teachers
{
    private readonly TeacherRule[] _rules; // indexed by Subject
    private readonly IRandomSource _random;
    private bool[] _askedYesterday;

    /// <param name="askedYesterday">Null on the first day of a semester: nobody was asked "yesterday".</param>
    public Teachers(IReadOnlyList<TeacherRule> rules, IRandomSource random, IReadOnlyList<bool>? askedYesterday = null)
    {
        _rules = rules.ToArray();
        _random = random;
        _askedYesterday = askedYesterday?.ToArray() ?? new bool[Subjects.Count];
    }

    public IReadOnlyList<TeacherRule> Rules => _rules;

    public IReadOnlyList<bool> AskedYesterday => _askedYesterday;

    // Teachers decide regardless of attendance — that's the only way a skip can get caught.
    public bool[] AskToday()
    {
        var yesterday = _askedYesterday;
        var asked = _rules.Select(rule => rule.ShouldAsk(subject => yesterday[(int)subject], _random)).ToArray();
        _askedYesterday = asked;
        return asked;
    }
}
