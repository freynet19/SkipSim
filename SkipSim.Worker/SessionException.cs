namespace SkipSim.Worker;

/// <summary>A semester can't be opened or saved for a reason the user can fix; the message says how.</summary>
public sealed class SessionException(string message, Exception? inner = null) : Exception(message, inner);
