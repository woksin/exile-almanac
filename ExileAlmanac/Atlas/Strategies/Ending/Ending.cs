using ExileAlmanac.Atlas.Strategies.Listing;

namespace ExileAlmanac.Atlas.Strategies.Ending;

/// <summary>Stops counting maps towards a strategy.</summary>
/// <param name="StrategyId">The strategy.</param>
[Command]
public record EndStrategy(StrategyId StrategyId)
{
    public Result<StrategyEnded, ValidationResult> Handle(Strategy? strategy, TimeProvider clock) => strategy is { EndedAt: null }
        ? new StrategyEnded(clock.GetUtcNow())
        : ValidationResult.Error("This strategy is not running.", [nameof(StrategyId)]);
}

[EventType("strategy-ended")]
public record StrategyEnded(DateTimeOffset EndedAt);
