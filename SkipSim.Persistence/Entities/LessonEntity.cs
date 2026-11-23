using SkipSim.Core;

namespace SkipSim.Persistence.Entities;

/// <summary>What happened to the student on one lesson of one day.</summary>
public sealed class LessonEntity
{
    public int SemesterId { get; set; }

    public int Day { get; set; }

    public Subject Subject { get; set; }

    public bool Attended { get; set; }

    public bool? WasAsked { get; set; }

    public bool Caught { get; set; }
}
