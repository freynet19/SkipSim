namespace SkipSim.Persistence.Entities;

/// <summary>One semester: its progress and everything needed to continue it.</summary>
public sealed class SemesterEntity
{
    public int Id { get; set; }

    public required string Strategy { get; set; }

    public int Days { get; set; }

    public int DaysPlayed { get; set; }

    public int TotalPleasure { get; set; }

    public bool Expelled { get; set; }

    public required bool[] AskedYesterday { get; set; }

    /// <summary>The generator's ulong state stored bit for bit: PostgreSQL has no unsigned bigint.</summary>
    public long RandomState { get; set; }

    public DateTimeOffset StartedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public List<TeacherRuleEntity> Rules { get; set; } = [];

    public List<LessonEntity> Lessons { get; set; } = [];
}
