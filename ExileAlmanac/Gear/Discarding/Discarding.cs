using ExileAlmanac.Gear.Notebook;

namespace ExileAlmanac.Gear.Discarding;

/// <summary>Takes an item out of the notebook, for one that was pasted by mistake.</summary>
/// <param name="ItemId">The item.</param>
[Command]
public record DiscardItem(NotebookItemId ItemId)
{
    public Result<KeptItemDiscarded, ValidationResult> Handle(NotebookItem? item, TimeProvider clock) => item switch
    {
        null or { Discarded: true } => ValidationResult.Error("This item is not in the notebook.", [nameof(ItemId)]),
        { Worn.Length: > 0 } => ValidationResult.Error("This item has been worn, so it stays as part of your gear history.", [nameof(ItemId)]),
        _ => new KeptItemDiscarded(clock.GetUtcNow())
    };
}

[EventType("kept-item-discarded")]
public record KeptItemDiscarded(DateTimeOffset DiscardedAt);
