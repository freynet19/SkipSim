using SkipSim.Core;

namespace SkipSim.Teacher;

/// <summary>The History service has nothing for a day the teacher needs: that day hasn't been played (or saved) yet.</summary>
public sealed class HistoryGapException(int day, Subject subject)
    : Exception($"The History service has no record of whether {subject} was asked on day {day}: that day hasn't been played yet.");
