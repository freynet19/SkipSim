namespace SkipSim.Worker;

public sealed class SimulationOptions
{
    public const string Section = "Simulation";

    public string Strategy { get; set; } = "always-attend";

    public TimeSpan DayInterval { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>Fixed seed for a reproducible run; null means a new random semester every time.</summary>
    public int? Seed { get; set; }
}
