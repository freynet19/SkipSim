using System.Diagnostics;

namespace SkipSim.Core;

public sealed record TeacherRule(TeacherRuleType Type, Subject? ConditionA = null, Subject? ConditionB = null)
{
    public bool ShouldAsk(IReadOnlyList<bool> askedYesterday, IRandomSource random) => Type switch
    {
        TeacherRuleType.Random50 => random.NextDouble() < 0.5,
        TeacherRuleType.ConditionalA => askedYesterday[(int)ConditionA!.Value],
        TeacherRuleType.XorAB => askedYesterday[(int)ConditionA!.Value] != askedYesterday[(int)ConditionB!.Value],
        _ => throw new UnreachableException($"Unknown rule type: {Type}")
    };
}
