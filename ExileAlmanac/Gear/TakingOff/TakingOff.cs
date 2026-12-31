using ExileAlmanac.Gear.Notebook;

namespace ExileAlmanac.Gear.TakingOff;

/// <summary>Notes that a worn item was taken off and its slot left empty.</summary>
/// <param name="ItemId">The item.</param>
[Command]
public record TakeOffItem(NotebookItemId ItemId)
{
    public Result<ItemTakenOff, ValidationResult> Handle(NotebookItem? item, TimeProvider clock) => item?.Worn.LastOrDefault() is { TakenOffAt: null }
        ? new ItemTakenOff(clock.GetUtcNow())
        : ValidationResult.Error("This item is not worn.", [nameof(ItemId)]);
}

[EventType("item-taken-off")]
public record ItemTakenOff(DateTimeOffset TakenOffAt);
