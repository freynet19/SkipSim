namespace SkipSim.Core;

public sealed class RandomRuleProvider : ITeacherRuleProvider
{
    private static readonly TeacherRuleType[] RuleTypes = Enum.GetValues<TeacherRuleType>();

    private readonly IRandomSource _random;

    public RandomRuleProvider(IRandomSource random) => _random = random;

    public TeacherRule[] GetRules()
    {
        var rules = new TeacherRule[Subjects.Count];
        foreach (var subject in Subjects.All)
            rules[(int)subject] = CreateRule();
        return rules;
    }

    /// <summary>One teacher's rule: a random type, and random subjects A and B where the type needs them.</summary>
    public TeacherRule CreateRule()
    {
        var type = RuleTypes[_random.Next(RuleTypes.Length)];
        if (type == TeacherRuleType.Random50)
            return new TeacherRule(type);

        var conditionA = RandomSubject(); // may equal the teacher's own subject
        if (type == TeacherRuleType.ConditionalA)
            return new TeacherRule(type, conditionA);

        Subject conditionB;
        do
        {
            conditionB = RandomSubject();
        } while (conditionB == conditionA); // B must differ from A

        return new TeacherRule(type, conditionA, conditionB);
    }

    private Subject RandomSubject() => Subjects.All[_random.Next(Subjects.Count)];
}
