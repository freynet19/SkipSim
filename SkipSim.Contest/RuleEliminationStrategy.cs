using System.Numerics;
using SkipSim.Core;
using Rule = (int Inputs, int Weight);

namespace SkipSim.Contest;

public sealed class RuleEliminationStrategy : ISkipStrategy
{
    // Scale both prior odds (1/6 for a copy, 1/15 for XOR) to integer weights.
    private const int OddsScale = 30;
    private const int CopyWeight = OddsScale / 6;
    private const int XorWeight = OddsScale / 15;
    private const int SemesterDays = 100;
    private const int InitialDays = 8;
    private const int RandomTeacherThreshold = 3;
    private const int PriorDays = 2;
    private const double PriorSkips = 5;

    private static readonly Subject[] Subjects = Enum.GetValues<Subject>();
    private static readonly Rule[] Rules = BuildRules();

    public string Name => "RuleElimination";

    public bool[] DecideDay(int day, IReadOnlyStudentHistory history)
    {
        var attend = new bool[Subjects.Length];
        Array.Fill(attend, true);
        var asked = new int[day + 1]; // Index 0 is the day before the semester.
        var quietDays = new int[Subjects.Length];
        if (!TryReadHistory(history, asked, quietDays))
            return attend;

        var odds = new double[Subjects.Length];
        var possibleQuietDays = 0;
        var predictable = 0;
        var alwaysQuiet = 0;
        for (var index = 0; index < Subjects.Length; index++)
        {
            var (weight, allQuiet) = EvaluateRules(1 << index, asked);
            if (weight == 0)
                continue;

            // A fair coin matches the observed answers with probability 2^-day.
            if (allQuiet)
                odds[index] = Math.ScaleB((double)weight / OddsScale, day);

            predictable++;
            possibleQuietDays += quietDays[index];
            if (quietDays[index] == day)
                alwaysQuiet++;
        }

        var dailyGain = EstimateDailyGain(day, possibleQuietDays, predictable, alwaysQuiet);
        var risk = RiskSettings(day, Subjects.Length - predictable);
        // Approximate past pleasure by the guaranteed daily treats.
        var minimumOdds = risk.Factor * (day + (SemesterDays - day) * dailyGain);
        var discount = risk.Discount * risk.Factor * (SemesterDays - day - 1);

        var skips = 0;
        // Safest first. Equal odds retain the original subject order.
        foreach (var index in Enumerable.Range(0, Subjects.Length).OrderByDescending(i => odds[i]))
        {
            var subjectOdds = odds[index];
            if (subjectOdds == 0)
                break;

            // If this teacher is random, the forecast overestimates future skips in this subject.
            var quietRate = (quietDays[index] + PriorSkips / Subjects.Length) / (day + PriorDays);
            var threshold = minimumOdds - discount * quietRate + skips * risk.Step;
            if (subjectOdds < threshold)
                continue;

            attend[index] = false;
            skips++;
        }
        return attend;
    }

    private static bool TryReadHistory(IReadOnlyStudentHistory history, int[] asked, int[] quietDays)
    {
        for (var day = 0; day < asked.Length - 1; day++)
        {
            foreach (var subject in Subjects)
            {
                var answer = history.WasAsked(day, subject);
                // A skipped lesson on a survived day was quiet.
                if (answer is null && history.Attended(day, subject))
                    return false;

                if (answer == true)
                    asked[day + 1] |= 1 << (int)subject;
                else
                    quietDays[(int)subject]++;
            }
        }
        return true;
    }

    private static double EstimateDailyGain(int day, int quietDays, int predictable, int alwaysQuiet)
    {
        if (day < InitialDays)
            return 1 + (quietDays + PriorSkips) / (day + PriorDays);

        // A teacher who has never asked is more likely to stay quiet.
        return 1 + 0.93 * alwaysQuiet + 0.63 * (predictable - alwaysQuiet);
    }

    // Risk coefficients were tuned on simulated semesters. Days are zero-based.
    private static (double Factor, double Step, double Discount) RiskSettings(int day, int randomTeachers)
    {
        if (day < InitialDays)
            return (0.3675, 1, 0);

        if (randomTeachers >= RandomTeacherThreshold)
            return (0.35, 3.5, day < 12 ? 0.22 : 0);

        return (0.3825, 3.5, day switch { 8 => 0.30, 11 => 0.05, _ => 0 });
    }

    private static Rule[] BuildRules()
    {
        var rules = new List<Rule>();
        for (var a = 0; a < Subjects.Length; a++)
            rules.Add((1 << a, CopyWeight));
        for (var a = 0; a < Subjects.Length; a++)
            for (var b = a + 1; b < Subjects.Length; b++)
                rules.Add(((1 << a) | (1 << b), XorWeight));
        return rules.ToArray();
    }

    private static bool Predict(int inputs, int yesterday) =>
        (BitOperations.PopCount((uint)(inputs & yesterday)) & 1) != 0;

    private static (int Weight, bool AllQuiet) EvaluateRules(int teacherBit, int[] asked)
    {
        var weight = 0;
        var allQuiet = true;
        foreach (var rule in Rules)
        {
            if (!MatchesHistory(rule.Inputs, teacherBit, asked))
                continue;

            weight += rule.Weight;
            if (Predict(rule.Inputs, asked[^1]))
                allQuiet = false;
        }
        return (weight, allQuiet);
    }

    private static bool MatchesHistory(int inputs, int teacherBit, int[] asked)
    {
        for (var day = 1; day < asked.Length; day++)
        {
            var wasAsked = (asked[day] & teacherBit) != 0;
            if (Predict(inputs, asked[day - 1]) != wasAsked)
                return false;
        }
        return true;
    }
}
