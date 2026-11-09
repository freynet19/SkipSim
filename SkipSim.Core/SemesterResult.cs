namespace SkipSim.Core;

public sealed record SemesterResult(
    string StrategyName,
    int TotalPleasure,
    double AveragePleasurePerDay,
    int DaysPlayed,
    bool Expelled,
    LessonResult[][] History,
    int[] TotalPleasureByDay);
