namespace SkipSim.Core;

/// <summary>What happened on one day. Day is zero-based, like the day passed to ISkipStrategy.</summary>
public sealed record DayResult(int Day, LessonResult[] Lessons, int TotalPleasure);
