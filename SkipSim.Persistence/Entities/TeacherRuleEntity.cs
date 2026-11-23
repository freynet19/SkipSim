using SkipSim.Core;

namespace SkipSim.Persistence.Entities;

/// <summary>The hidden rule of one subject's teacher in one semester.</summary>
public sealed class TeacherRuleEntity
{
    public int SemesterId { get; set; }

    public Subject Subject { get; set; }

    public TeacherRuleType Type { get; set; }

    public Subject? ConditionA { get; set; }

    public Subject? ConditionB { get; set; }
}
