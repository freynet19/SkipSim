using Microsoft.Extensions.Options;

namespace SkipSim.Worker;

/// <summary>
///     Opens a new or saved semester, then plays and saves one day per interval
///     until the semester is over or the application is asked to stop.
/// </summary>
public sealed class SimulationWorker(
    SemesterSessions sessions,
    IDayReporter reporter,
    TimeProvider timeProvider,
    IOptions<SimulationOptions> options,
    IHostApplicationLifetime lifetime) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await RunAsync(stoppingToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // A bug, not a situation the user can fix: let the host log it and stop, but don't exit with "success".
            Environment.ExitCode = 1;
            throw;
        }
    }

    private async Task RunAsync(CancellationToken stoppingToken)
    {
        SemesterSession session;
        try
        {
            session = await sessions.OpenAsync(stoppingToken);
        }
        catch (SessionException ex)
        {
            Fail(ex);
            return;
        }

        var interval = options.Value.DayInterval;
        reporter.ReportStart(session, interval);

        using var timer = new PeriodicTimer(interval, timeProvider);
        try
        {
            do
            {
                var day = session.Semester.PlayDay();
                await sessions.SaveDayAsync(session);
                reporter.ReportDay(session.Semester, day);
            } while (!session.Semester.IsOver && await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // Stopped by a key press or Ctrl+C — still report where the semester ended.
        }
        catch (SessionException ex)
        {
            Fail(ex);
            return;
        }

        reporter.ReportFinished(session.Semester);
        lifetime.StopApplication();
    }

    private void Fail(SessionException ex)
    {
        reporter.ReportFailure(ex.Message);
        Environment.ExitCode = 1;
        lifetime.StopApplication();
    }
}
