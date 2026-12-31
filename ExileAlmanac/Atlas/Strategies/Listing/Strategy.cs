using ExileAlmanac.Atlas.Strategies.Ending;
using ExileAlmanac.Atlas.Strategies.Starting;

namespace ExileAlmanac.Atlas.Strategies.Listing;

/// <summary>A plan the player mapped with.</summary>
/// <param name="Id">The strategy.</param>
/// <param name="Name">Its name.</param>
/// <param name="Plan">What it uses.</param>
/// <param name="StartedAt">When it started.</param>
/// <param name="EndedAt">When the player ended it. A strategy also stops counting when a later one starts.</param>
[ReadModel]
public record Strategy(StrategyId Id, string Name, string Plan, DateTimeOffset StartedAt, DateTimeOffset? EndedAt)
{
    public static Strategy Reduce(StrategyStarted started, Strategy? current, EventContext context) =>
        new(Guid.Parse(context.EventSourceId.Value), started.Name, started.Plan, started.StartedAt, null);

    public static Strategy? Reduce(StrategyEnded ended, Strategy? current) =>
        current is null ? null : current with { EndedAt = ended.EndedAt };

    /// <summary>Finds the strategy that was running at some time.</summary>
    /// <param name="strategies">Every strategy.</param>
    /// <param name="at">The time.</param>
    /// <returns>The strategy, or null when none was running.</returns>
    internal static Strategy? RunningAt(IEnumerable<Strategy> strategies, DateTimeOffset at) =>
        strategies.Where(strategy => strategy.StartedAt <= at).MaxBy(strategy => strategy.StartedAt) is { } latest && (latest.EndedAt is null || latest.EndedAt > at) ? latest : null;
}
