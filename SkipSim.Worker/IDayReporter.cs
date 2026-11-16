using SkipSim.Core;

namespace SkipSim.Worker;

public interface IDayReporter
{
    void ReportStart(Semester semester, TimeSpan dayInterval);

    void ReportDay(Semester semester, DayResult day);

    void ReportFinished(Semester semester);
}
