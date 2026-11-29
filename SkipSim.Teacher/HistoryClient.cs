using System.Net;
using SkipSim.Contracts;
using SkipSim.Core;

namespace SkipSim.Teacher;

/// <summary>Talks to the History service: reads who was asked on a day and records this teacher's answer.</summary>
public sealed class HistoryClient(HttpClient http)
{
    public async Task<bool> GetAskedAsync(Guid semesterId, int day, Subject subject, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync(Routes.Asked(semesterId, day, subject), cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
            throw new HistoryGapException(day, subject);
        response.EnsureSuccessStatusCode();

        var record = await response.Content.ReadFromJsonAsync<AskedRecord>(cancellationToken);
        return record!.Asked;
    }

    public async Task RecordAskedAsync(
        Guid semesterId, int day, Subject subject, bool asked, CancellationToken cancellationToken)
    {
        using var response = await http.PutAsJsonAsync(
            Routes.Asked(semesterId, day, subject), new AskedRecord(asked), cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
