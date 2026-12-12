namespace SkipSim.IntegrationTests.Infrastructure;

/// <summary>A clock that moves a minute forward on every read, so "most recently updated" is never a tie.</summary>
internal sealed class SteppingClock : TimeProvider
{
    private DateTimeOffset _now = new(2026, 9, 1, 9, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => _now = _now.AddMinutes(1);
}
