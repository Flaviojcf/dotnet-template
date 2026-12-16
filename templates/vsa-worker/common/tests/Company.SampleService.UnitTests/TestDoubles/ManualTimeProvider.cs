namespace Company.SampleService.UnitTests.TestDoubles;

/// <summary>Clock moved by hand, so heartbeat timeouts are tested without waiting.</summary>
public sealed class ManualTimeProvider : TimeProvider
{
    private DateTimeOffset _now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow()
    {
        return _now;
    }

    public void Advance(TimeSpan delta)
    {
        _now += delta;
    }
}
