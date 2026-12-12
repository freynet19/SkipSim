using SkipSim.Core;

namespace SkipSim.Worker;

public interface IDayReporter
{
    void ReportFailure(string reason);

    void ReportStart(SemesterSession session, TimeSpan dayInterval);

    void ReportDay(Semester semester, DayResult day);

    void ReportFinished(Semester semester);
}
