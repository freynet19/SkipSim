using Microsoft.Extensions.Options;
using SkipSim.Core;

namespace SkipSim.Worker;

/// <summary>Plays one day per interval until the semester is over or the application is asked to stop.</summary>
public sealed class SimulationWorker(
    Semester semester,
    IDayReporter reporter,
    TimeProvider timeProvider,
    IOptions<SimulationOptions> options,
    IHostApplicationLifetime lifetime) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = options.Value.DayInterval;
        reporter.ReportStart(semester, interval);

        using var timer = new PeriodicTimer(interval, timeProvider);
        try
        {
            do
            {
                reporter.ReportDay(semester, semester.PlayDay());
            } while (!semester.IsOver && await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // Stopped by a key press or Ctrl+C — still report where the semester ended.
        }

        reporter.ReportFinished(semester);
        lifetime.StopApplication();
    }
}
