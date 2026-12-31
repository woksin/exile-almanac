using ExileAlmanac.Atlas.Waystones;
using ExileAlmanac.Gear.Notebook;

namespace ExileAlmanac.Gear.Wanted.Starting;

/// <summary>Copied lines a player can pick from when drafting a wish from a notebook item.</summary>
[ReadModel]
public record WishStarter(string Name, string ItemClass, WaystoneLine[] Lines)
{
    /// <summary>Reads the source item, including an item that is worn.</summary>
    public static ISubject<WishStarter> WishFromItem(string itemId, IReadModels models) =>
        models.Observe<NotebookItem>().Select(items => items.FirstOrDefault(item => !item.Discarded && item.Id.Value.ToString() == itemId) is { } from
            ? new WishStarter(from.Item.Name, from.Item.Class, WishMatch.LinesOf(from.Item))
            : new WishStarter(string.Empty, string.Empty, [])).AsLiveQuery();
}
