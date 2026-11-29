namespace SkipSim.StudentClient;

public sealed class StudentOptions
{
    public const string Section = "Student";

    public string Strategy { get; set; } = "quiet-streak";

    public TimeSpan DayInterval { get; set; } = TimeSpan.FromSeconds(1);
}
