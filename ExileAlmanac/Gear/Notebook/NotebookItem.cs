using ExileAlmanac.Gear.Correcting;
using ExileAlmanac.Gear.Discarding;
using ExileAlmanac.Gear.Keeping;
using ExileAlmanac.Gear.Noting;
using ExileAlmanac.Gear.PuttingOn;
using ExileAlmanac.Gear.TakingOff;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Gear.Notebook;

/// <summary>Once that an item was put on.</summary>
/// <param name="Character">By whom.</param>
/// <param name="Slot">Where.</param>
/// <param name="At">When.</param>
/// <param name="TakenOffAt">When it was taken off, unless another item took its place.</param>
public record Wearing(string Character, GearSlot Slot, DateTimeOffset At, DateTimeOffset? TakenOffAt);

/// <summary>An item the player kept, as recorded.</summary>
/// <param name="Id">The entry.</param>
/// <param name="Text">The item as it was copied.</param>
/// <param name="Item">The item.</param>
/// <param name="Origin">How the player came by it, as last corrected.</param>
/// <param name="PaidDivine">What was paid, or 0.</param>
/// <param name="Craft">The crafting project it came out of, or empty.</param>
/// <param name="Note">The latest note.</param>
/// <param name="KeptAt">When it was kept.</param>
/// <param name="Worn">Each time it was put on, in the order noted.</param>
/// <param name="Discarded">Whether it was taken out of the notebook.</param>
[ReadModel]
public record NotebookItem(
    NotebookItemId Id, string Text, ItemText Item, ItemOrigin Origin, double PaidDivine, string Craft, string Note, DateTimeOffset KeptAt, Wearing[] Worn, bool Discarded)
{
    public static NotebookItem? Reduce(ItemKept kept, NotebookItem? current, EventContext context) => ItemText.Parse(kept.Text) is { } item
        ? new(Guid.Parse(context.EventSourceId.Value), kept.Text, item, kept.Origin, kept.PaidDivine, kept.Craft, kept.Note, kept.KeptAt, [], false)
        : current;

    public static NotebookItem? Reduce(ItemNoted noted, NotebookItem? current) => current is null ? null : current with { Note = noted.Note };

    public static NotebookItem? Reduce(ItemOriginCorrected corrected, NotebookItem? current) =>
        current is null ? null : current with { Origin = corrected.Origin, PaidDivine = corrected.PaidDivine, Craft = corrected.Craft };

    public static NotebookItem? Reduce(KeptItemDiscarded discarded, NotebookItem? current) => current is null ? null : current with { Discarded = true };

    public static NotebookItem? Reduce(ItemPutOn putOn, NotebookItem? current) =>
        current is null ? null : current with { Worn = [.. current.Worn, new(putOn.Character, putOn.Slot, putOn.PutOnAt, null)] };

    public static NotebookItem? Reduce(ItemTakenOff takenOff, NotebookItem? current) => current is null or { Worn.Length: 0 }
        ? current
        : current with { Worn = [.. current.Worn[..^1], current.Worn[^1] with { TakenOffAt = takenOff.TakenOffAt }] };
}
