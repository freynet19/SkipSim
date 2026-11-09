namespace SkipSim.Worker;

/// <summary>Stops the application when the user presses a key.</summary>
public sealed class KeyPressWatcher(IHostApplicationLifetime lifetime) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Console reads block and can't be cancelled, so run them on the thread pool and stop waiting
        // on shutdown instead of holding the host until someone presses a key.
        var keyPressed = await Task.Run(WaitForKey, CancellationToken.None).WaitAsync(stoppingToken);
        if (keyPressed)
            lifetime.StopApplication();
    }

    // Single key presses can't be read from a redirected stdin (e.g. piped input), so wait for a line there.
    private static bool WaitForKey()
    {
        if (!Console.IsInputRedirected)
        {
            Console.ReadKey(intercept: true);
            return true;
        }

        return Console.In.ReadLine() is not null; // null means stdin was closed: no keyboard, nothing to wait for
    }
}
