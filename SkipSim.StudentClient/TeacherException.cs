namespace SkipSim.StudentClient;

/// <summary>A teacher service couldn't be reached or refused the lesson; the message says which and why.</summary>
public sealed class TeacherException(string message, Exception? inner = null) : Exception(message, inner);
