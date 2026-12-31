using ExileAlmanac.Atlas.Drops.Listing;
using ExileAlmanac.Atlas.Runs;

namespace ExileAlmanac.Atlas.Drops.LeavingOut;

/// <summary>Keeps a map out of the drop rates, because the player did not log everything in it.</summary>
/// <param name="RunId">The map.</param>
[Command]
public record LeaveOutDrops(MapRunId RunId)
{
    public Result<RunDropsMissed, ValidationResult> Handle(DropMark? mark, TimeProvider clock) => mark is { LeftOut: true }
        ? ValidationResult.Error("This map is already left out.", [nameof(RunId)])
        : new RunDropsMissed(clock.GetUtcNow());
}

public class LeaveOutDropsValidator : CommandValidator<LeaveOutDrops>
{
    public LeaveOutDropsValidator() => RuleFor(command => command.RunId).NotNull();
}

[EventType("run-drops-missed")]
public record RunDropsMissed(DateTimeOffset MissedAt);
