namespace SkipSim.Core;

/// <summary>
///     Обёртка над накопленной по дням историей движка, реализующая публичный контракт
///     IReadOnlyStudentHistory — стратегии не видят внутреннее представление (ClassResult[][]).
/// </summary>
public sealed class StudentHistory : IReadOnlyStudentHistory
{
    private readonly IReadOnlyList<ClassResult[]> _days;

    public StudentHistory(IReadOnlyList<ClassResult[]> days) => _days = days;

    public bool Attended(int day, Subject subject) => _days[day][(int)subject].Attended;

    public bool? WasAsked(int day, Subject subject) => _days[day][(int)subject].WasAsked;
}