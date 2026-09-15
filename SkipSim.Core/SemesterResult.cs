namespace SkipSim.Core;

public sealed record SemesterResult(
    string StrategyName,
    int TotalPleasure,
    double AveragePleasurePerDay,
    int DaysSurvived,
    bool Expelled,
    ClassResult[][] History,
    int[] DayPleasures);