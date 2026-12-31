using ExileAlmanac.Atlas.Strategies.Listing;

namespace ExileAlmanac.Atlas.Strategies.Starting;

/// <summary>Starts mapping with a plan. Every map from now on counts towards it, until it ends or another one starts.</summary>
/// <param name="StrategyId">The new strategy.</param>
/// <param name="Name">What to call it.</param>
/// <param name="Plan">The tablets, waystone modifiers and atlas passives it uses.</param>
[Command]
public record StartStrategy(StrategyId StrategyId, string Name, string Plan)
{
    public Result<StrategyStarted, ValidationResult> Handle(Strategy? strategy, TimeProvider clock) => strategy is null
        ? new StrategyStarted(Name.Trim(), Plan.Trim(), clock.GetUtcNow())
        : ValidationResult.Error("This strategy was already started.", [nameof(StrategyId)]);
}

public class StartStrategyValidator : CommandValidator<StartStrategy>
{
    public StartStrategyValidator()
    {
        RuleFor(command => command.StrategyId).NotNull().NotEqual(StrategyId.NotSet);
        RuleFor(command => command.Name).NotEmpty().WithMessage("Give the strategy a name.").MaximumLength(80).WithMessage("Use at most 80 characters for the name.");
        RuleFor(command => command.Plan).NotNull().MaximumLength(2000).WithMessage("Use at most 2,000 characters for the plan.");
    }
}

[EventType("strategy-started")]
public record StrategyStarted(string Name, string Plan, DateTimeOffset StartedAt);
