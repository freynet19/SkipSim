namespace SkipSim.Contracts;

/// <summary>Student → Teacher: does the student come to today's lesson.</summary>
public sealed record LessonRequest(bool Attending);
