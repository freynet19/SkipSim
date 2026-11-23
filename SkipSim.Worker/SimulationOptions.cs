namespace SkipSim.Worker;

public sealed class SimulationOptions
{
    public const string Section = "Simulation";

    public RunMode Mode { get; set; } = RunMode.New;

    /// <summary>Only used for a new semester: a resumed one keeps the strategy it was started with.</summary>
    public string Strategy { get; set; } = "always-attend";

    public TimeSpan DayInterval { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>Fixed seed for a reproducible new semester; null means a random one every time.</summary>
    public int? Seed { get; set; }
}
