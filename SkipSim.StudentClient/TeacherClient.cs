using System.Net.Http.Json;
using System.Text.Json;
using Polly;
using SkipSim.Contracts;
using SkipSim.Core;

namespace SkipSim.StudentClient;

/// <summary>Calls the teacher service of a subject: "I'm coming / skipping today" → what the student learns.</summary>
public sealed class TeacherClient(IHttpClientFactory clients)
{
    public async Task<LessonResult> AttendAsync(
        Guid semesterId, int day, Subject subject, bool attending, CancellationToken cancellationToken)
    {
        var http = clients.CreateClient(ServiceNames.Teacher(subject));
        HttpResponseMessage response;
        try
        {
            response = await http.PostAsJsonAsync(Routes.Lesson(semesterId, day), new LessonRequest(attending), cancellationToken);
        }
        // ExecutionRejectedException: the resilience handler gave up (timeout, or the circuit breaker is open).
        catch (Exception ex) when (ex is HttpRequestException or ExecutionRejectedException)
        {
            throw new TeacherException($"Can't reach the {subject} teacher: {ex.Message}", ex);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
                throw new TeacherException(
                    $"The {subject} teacher answered {(int)response.StatusCode}: {await ReadProblemAsync(response, cancellationToken)}");

            var lesson = await response.Content.ReadFromJsonAsync<LessonResponse>(cancellationToken);
            return lesson!.ToLessonResult(attending);
        }
    }

    private static async Task<string> ReadProblemAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        try
        {
            using var problem = JsonDocument.Parse(body);
            return problem.RootElement.TryGetProperty("detail", out var detail) ? detail.GetString() ?? body : body;
        }
        catch (JsonException)
        {
            return body;
        }
    }
}
