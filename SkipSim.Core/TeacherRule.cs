using System.Diagnostics;

namespace SkipSim.Core;

public sealed record TeacherRule(TeacherRuleType Type, Subject? ConditionA = null, Subject? ConditionB = null)
{
    /// <summary>The subjects whose "asked yesterday" this rule looks at.</summary>
    public IReadOnlyList<Subject> DependsOn => Type switch
    {
        TeacherRuleType.Random50 => [],
        TeacherRuleType.ConditionalA => [ConditionA!.Value],
        TeacherRuleType.XorAB => [ConditionA!.Value, ConditionB!.Value],
        _ => throw new UnreachableException($"Unknown rule type: {Type}")
    };

    /// <param name="askedYesterday">Whether a subject was asked yesterday; only called for <see cref="DependsOn" />.</param>
    public bool ShouldAsk(Func<Subject, bool> askedYesterday, IRandomSource random) => Type switch
    {
        TeacherRuleType.Random50 => random.NextDouble() < 0.5,
        TeacherRuleType.ConditionalA => askedYesterday(ConditionA!.Value),
        TeacherRuleType.XorAB => askedYesterday(ConditionA!.Value) != askedYesterday(ConditionB!.Value),
        _ => throw new UnreachableException($"Unknown rule type: {Type}")
    };
}
