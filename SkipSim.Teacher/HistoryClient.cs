using System.Net;
using SkipSim.Contracts;
using SkipSim.Core;

namespace SkipSim.Teacher;

/// <summary>Reads from the History service who was asked on a day. Writes don't go here: they go through the queue.</summary>
public sealed class HistoryClient(HttpClient http)
{
    public async Task<bool> GetAskedAsync(Guid semesterId, int day, Subject subject, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync(Routes.Asked(semesterId, day, subject), cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
            throw new HistoryGapException(day, subject);
        response.EnsureSuccessStatusCode();

        var record = await response.Content.ReadFromJsonAsync<HistoryRecord>(cancellationToken);
        return record!.Asked;
    }
}
