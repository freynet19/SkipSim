namespace SkipSim.Core;

public sealed record TeacherRule(TeacherRuleType Type, Subject? ConditionA = null, Subject? ConditionB = null)
{
    public bool ShouldAsk(bool wasAskedAYesterday, bool wasAskedBYesterday, Random rng)
    {
        return Type switch
        {
            TeacherRuleType.Random50 => rng.NextDouble() < 0.5,
            TeacherRuleType.ConditionalA => wasAskedAYesterday,
            TeacherRuleType.XorAB => wasAskedAYesterday != wasAskedBYesterday,
            _ => false
        };
    }
}