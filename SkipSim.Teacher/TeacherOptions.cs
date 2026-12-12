using SkipSim.Core;

namespace SkipSim.Teacher;

public sealed class TeacherOptions
{
    public const string Section = "Teacher";

    /// <summary>The subject this instance teaches: one service runs per subject.</summary>
    public Subject? Subject { get; set; }
}
