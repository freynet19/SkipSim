namespace SkipSim.Core;

public enum TeacherRuleType
{
    Random50,     // ask with probability 50%
    ConditionalA, // ask if subject A was asked yesterday
    XorAB         // ask if exactly one of subjects A and B was asked yesterday
}
