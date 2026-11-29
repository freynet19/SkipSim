using SkipSim.Core;

namespace SkipSim.Contracts;

/// <summary>Names the services are registered under in the AppHost and found by through service discovery.</summary>
public static class ServiceNames
{
    public const string History = "history";

    public static string Teacher(Subject subject) => $"teacher-{subject.ToString().ToLowerInvariant()}";

    /// <summary>The address an HttpClient uses to reach a service; service discovery resolves the host.</summary>
    public static Uri Address(string service) => new($"http://{service}");
}
