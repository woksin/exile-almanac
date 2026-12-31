using ExileAlmanac.Atlas.Drops.Listing;

namespace ExileAlmanac.Atlas.Drops.Correcting;

/// <summary>Takes back a drop that was logged by mistake.</summary>
/// <param name="DropId">The drop.</param>
[Command]
public record TakeBackDrop(DropId DropId)
{
    public Result<DropLoggedByMistake, ValidationResult> Handle(Drop? drop) => drop is not null
        ? new DropLoggedByMistake()
        : ValidationResult.Error("This drop was already taken back.", [nameof(DropId)]);
}

[EventType("drop-logged-by-mistake")]
public record DropLoggedByMistake;
