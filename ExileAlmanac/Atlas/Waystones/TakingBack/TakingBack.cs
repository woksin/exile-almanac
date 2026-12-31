using ExileAlmanac.Atlas.Waystones.Opened;

namespace ExileAlmanac.Atlas.Waystones.TakingBack;

/// <summary>Takes back that a waystone was opened: the player kept it, sold it or pressed by mistake.</summary>
/// <param name="WaystoneId">The waystone.</param>
[Command]
public record TakeBackWaystone(OpenedWaystoneId WaystoneId)
{
    public Result<WaystoneOpenedByMistake, ValidationResult> Handle(OpenedWaystone? waystone, TimeProvider clock) => waystone is not null
        ? new WaystoneOpenedByMistake(clock.GetUtcNow())
        : ValidationResult.Error("This waystone was already taken back.", [nameof(WaystoneId)]);
}

[EventType("waystone-opened-by-mistake")]
public record WaystoneOpenedByMistake(DateTimeOffset TakenBackAt);
