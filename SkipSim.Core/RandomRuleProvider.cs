namespace SkipSim.Core;

public class RandomRuleProvider : ITeacherRuleProvider
{
    private readonly Subject[] _allSubjects;
    private readonly Random _rng;
    private readonly TeacherRuleType[] _ruleTypes;

    public RandomRuleProvider(Random? rng = null)
    {
        _rng = rng ?? new Random();
        _allSubjects = Enum.GetValues<Subject>();
        _ruleTypes = Enum.GetValues<TeacherRuleType>();
    }

    public TeacherRule[] GetRules()
    {
        var rules = new TeacherRule[_allSubjects.Length];

        foreach (var subject in _allSubjects)
        {
            var type = _ruleTypes[_rng.Next(_ruleTypes.Length)];

            Subject? conditionA = null;
            Subject? conditionB = null;

            if (type == TeacherRuleType.ConditionalA || type == TeacherRuleType.XorAB)
            {
                conditionA = _allSubjects[_rng.Next(_allSubjects.Length)]; // may equal the teacher's own subject

                if (type == TeacherRuleType.XorAB)
                    do
                    {
                        conditionB = _allSubjects[_rng.Next(_allSubjects.Length)];
                    } while (conditionB == conditionA); // B must differ from A
            }

            rules[(int)subject] = new TeacherRule(type, conditionA, conditionB);
        }

        return rules;
    }
}