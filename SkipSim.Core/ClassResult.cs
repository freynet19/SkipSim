namespace SkipSim.Core;

/// <summary>WasAsked is null when the student skipped the class (so it was never found out).</summary>
public sealed record ClassResult(bool Attended, bool? WasAsked, bool Expelled);