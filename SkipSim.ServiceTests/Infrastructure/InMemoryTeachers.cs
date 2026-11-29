namespace SkipSim.ServiceTests.Infrastructure;

/// <summary>Hands the student's named HTTP clients to in-memory teacher services instead of real addresses.</summary>
internal sealed class InMemoryTeachers(IReadOnlyDictionary<string, TeacherApp> teachers) : IHttpClientFactory
{
    public HttpClient CreateClient(string name) => teachers[name].CreateClient();
}
