namespace SkipSim.Core;

public class SemesterEngine
{
    private readonly SemesterConfig _config;
    private readonly Random _rng;
    private readonly ITeacherRuleProvider _ruleProvider;

    public SemesterEngine(SemesterConfig? config = null, ITeacherRuleProvider? ruleProvider = null, Random? rng = null)
    {
        _config = config ?? new SemesterConfig();
        _ruleProvider = ruleProvider ?? new RandomRuleProvider();
        _rng = rng ?? new Random();
    }

    public SemesterResult Run(ISkipStrategy strategy)
    {
        var rules = _ruleProvider.GetRules(); // indexed by Subject
        var history = new List<ClassResult[]>();
        var historyView = new StudentHistory(history);
        var dayPleasures = new List<int>();
        var accumulatedPleasure = 0;
        var expelled = false;

        for (var day = 0; day < _config.Days && !expelled; day++)
        {
            var decisions = strategy.DecideDay(day, historyView);

            var dayResults = new ClassResult[_config.ClassesPerDay];
            var dayPleasure = 0;

            // Placeholder entries in case the loop below breaks early on expulsion.
            for (var i = 0; i < _config.ClassesPerDay; i++) dayResults[i] = new ClassResult(false, null, false);

            for (var subjIdx = 0; subjIdx < _config.ClassesPerDay; subjIdx++)
            {
                var attended = decisions[subjIdx];
                var subjectExpelled = false;

                // The teacher's decision is computed regardless of attendance — that's the only way
                // an absence can be "caught" (attended + asked would be a normal roll call, not a catastrophe).
                var wasAskedAYesterday = rules[subjIdx].Type != TeacherRuleType.Random50
                                          && GetWasAskedYesterday(history, day, rules[subjIdx].ConditionA!.Value);
                var wasAskedBYesterday = rules[subjIdx].Type == TeacherRuleType.XorAB
                                          && GetWasAskedYesterday(history, day, rules[subjIdx].ConditionB!.Value);
                var teacherAsked = rules[subjIdx].ShouldAsk(wasAskedAYesterday, wasAskedBYesterday, _rng);

                // The student only learns wasAsked if they actually attended.
                bool? wasAsked = attended ? teacherAsked : null;

                if (!attended && teacherAsked)
                {
                    expelled = true;
                    dayPleasure = 0; // wipes today's partial pleasure too, not just the pirozhok
                    subjectExpelled = true;
                }

                dayResults[subjIdx] = new ClassResult(attended, wasAsked, subjectExpelled);

                if (!attended && !expelled)
                    dayPleasure += 1;

                if (expelled)
                    break;
            }

            if (!expelled)
                dayPleasure += 1; // pirozhok

            // Catastrophe wipes the whole semester's pleasure, not just today's.
            accumulatedPleasure = expelled ? 0 : accumulatedPleasure + dayPleasure;

            history.Add(dayResults);
            dayPleasures.Add(dayPleasure);
        }

        var daysSurvived = history.Count;
        var averagePleasurePerDay = daysSurvived > 0
            ? (double)accumulatedPleasure / daysSurvived
            : 0.0;

        return new SemesterResult(
            strategy.Name,
            accumulatedPleasure,
            averagePleasurePerDay,
            daysSurvived,
            expelled,
            history.ToArray(),
            dayPleasures.ToArray());
    }

    private static bool GetWasAskedYesterday(IReadOnlyList<ClassResult[]> history, int currentDay, Subject subject)
    {
        if (currentDay == 0)
            return false; // First day: nobody was asked "yesterday" by definition.

        return history[currentDay - 1][(int)subject].WasAsked == true;
    }
}