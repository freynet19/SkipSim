namespace SkipSim.Core;

/// <summary>The six teachers of a semester: their hidden rules plus who was asked yesterday.</summary>
public sealed class Teachers
{
    private readonly TeacherRule[] _rules; // indexed by Subject
    private readonly Random _rng;
    private bool[] _askedYesterday = new bool[Subjects.Count]; // first day: nobody was asked "yesterday"

    public Teachers(TeacherRule[] rules, Random rng)
    {
        _rules = rules;
        _rng = rng;
    }

    // Teachers decide regardless of attendance — that's the only way a skip can get caught.
    public bool[] AskToday()
    {
        var asked = _rules.Select(rule => rule.ShouldAsk(_askedYesterday, _rng)).ToArray();
        _askedYesterday = asked;
        return asked;
    }
}
