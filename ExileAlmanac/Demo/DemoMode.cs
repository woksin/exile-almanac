namespace ExileAlmanac.Demo;

/// <summary>Whether the almanac shows invented play. It then has an event store of its own, so nothing real is ever in reach.</summary>
/// <param name="On">Whether it does.</param>
public record DemoMode(bool On)
{
    /// <summary>The setting that turns it on, <c>Almanac__Demo</c> as an environment variable.</summary>
    public const string Setting = "Almanac:Demo";

    /// <summary>The event store for invented play.</summary>
    public const string EventStore = "ExileAlmanacDemo";

    /// <summary>What to say when somebody tries to bring real play in.</summary>
    public const string Refusal = "This almanac shows invented play and takes nothing else. Start it without Almanac__Demo to use your own.";
}
