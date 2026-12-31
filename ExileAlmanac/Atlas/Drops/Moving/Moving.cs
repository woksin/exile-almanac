using Cratis.Arc.Chronicle.ReadModels;
using ExileAlmanac.Atlas.Drops.Listing;

namespace ExileAlmanac.Atlas.Drops.Moving;

/// <summary>Moves a drop to the map it really came from.</summary>
/// <param name="DropId">The drop.</param>
/// <param name="RunId">The map.</param>
[Command]
public record MoveDrop(DropId DropId, string RunId)
{
    [Unprotected("Recorded maps are never removed, so the one found here stays.")]
    public async Task<Result<DropMoved, ValidationResult>> Handle(Drop? drop, IReadModels models, TimeProvider clock)
    {
        if (drop is null)
            return ValidationResult.Error("This drop is no longer logged.", [nameof(DropId)]);

        return (await DropBook.Maps(models)).Any(run => run.Id == RunId)
            ? new DropMoved(RunId, clock.GetUtcNow())
            : ValidationResult.Error("That map is not in your log.", [nameof(RunId)]);
    }
}

[EventType("drop-moved")]
public record DropMoved(string RunId, DateTimeOffset MovedAt);
