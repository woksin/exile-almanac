namespace ExileAlmanac.Specs.Recap.Capsules;

/// <summary>A clock that stands still.</summary>
/// <param name="now">The time it shows.</param>
sealed class Clock(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
