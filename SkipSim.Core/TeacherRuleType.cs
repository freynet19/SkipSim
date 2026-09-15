namespace SkipSim.Core;

public enum TeacherRuleType
{
    Random50, // Спросить случайно с вероятностью 50%
    ConditionalA, // Спросить, если вчера спросили по предмету A
    XorAB // XOR: спросить, если (A вчера) != (B вчера)
}