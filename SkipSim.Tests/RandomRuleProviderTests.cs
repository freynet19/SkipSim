using SkipSim.Core;
using SkipSim.Tests.Fakes;

namespace SkipSim.Tests;

public class RandomRuleProviderTests
{
    private const int Random50 = (int)TeacherRuleType.Random50;
    private const int ConditionalA = (int)TeacherRuleType.ConditionalA;
    private const int XorAB = (int)TeacherRuleType.XorAB;

    [Fact]
    public void BuildsEachTeachersRuleFromTheRandomSource()
    {
        int[] script =
        [
            Random50,                                     // Calculus
            ConditionalA, (int)Subject.Programming,       // LinearAlgebra
            XorAB, (int)Subject.Physics,                  // DiscreteMath: A
            (int)Subject.Physics, (int)Subject.Calculus,  //   B equal to A is re-rolled
            ConditionalA, (int)Subject.Programming,       // Programming: A may be the teacher's own subject
            Random50,                                     // Physics
            Random50                                      // English
        ];

        var rules = new RandomRuleProvider(new ScriptedRandomSource(ints: script)).GetRules();

        TeacherRule[] expected =
        [
            new(TeacherRuleType.Random50),
            new(TeacherRuleType.ConditionalA, Subject.Programming),
            new(TeacherRuleType.XorAB, Subject.Physics, Subject.Calculus),
            new(TeacherRuleType.ConditionalA, Subject.Programming),
            new(TeacherRuleType.Random50),
            new(TeacherRuleType.Random50)
        ];
        Assert.Equal(expected, rules);
    }

    [Fact]
    public void RulesAlwaysHaveExactlyTheConditionsTheirTypeNeeds()
    {
        for (var seed = 0; seed < 1000; seed++)
        {
            var rules = new RandomRuleProvider(new SystemRandomSource(new Random(seed))).GetRules();

            Assert.Equal(Subjects.Count, rules.Length);
            Assert.All(rules, rule =>
            {
                switch (rule.Type)
                {
                    case TeacherRuleType.Random50:
                        Assert.Null(rule.ConditionA);
                        Assert.Null(rule.ConditionB);
                        break;
                    case TeacherRuleType.ConditionalA:
                        Assert.NotNull(rule.ConditionA);
                        Assert.Null(rule.ConditionB);
                        break;
                    case TeacherRuleType.XorAB:
                        Assert.NotNull(rule.ConditionA);
                        Assert.NotNull(rule.ConditionB);
                        Assert.NotEqual(rule.ConditionA, rule.ConditionB);
                        break;
                }
            });
        }
    }
}
