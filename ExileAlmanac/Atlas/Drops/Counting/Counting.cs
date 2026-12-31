using ExileAlmanac.Atlas.Drops.Listing;
using ExileAlmanac.Atlas.Runs;

namespace ExileAlmanac.Atlas.Drops.Counting;

/// <summary>Counts a map in the drop rates again after it was left out.</summary>
/// <param name="RunId">The map.</param>
[Command]
public record CountDrops(MapRunId RunId)
{
    public Result<RunDropsCounted, ValidationResult> Handle(DropMark? mark, TimeProvider clock) => mark is { LeftOut: true }
        ? new RunDropsCounted(clock.GetUtcNow())
        : ValidationResult.Error("This map was not left out.", [nameof(RunId)]);
}

public class CountDropsValidator : CommandValidator<CountDrops>
{
    public CountDropsValidator() => RuleFor(command => command.RunId).NotNull();
}

[EventType("run-drops-counted")]
public record RunDropsCounted(DateTimeOffset CountedAt);
