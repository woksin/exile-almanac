using ExileAlmanac.Atlas.Drops.Maps;
using ExileAlmanac.Vault.Hindsight;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Atlas.Drops.Listing;

/// <summary>A drop with where it came from and what it was and is worth.</summary>
/// <param name="Id">The drop.</param>
/// <param name="Name">What it is counted as.</param>
/// <param name="Title">Its own name.</param>
/// <param name="Count">How many.</param>
/// <param name="FoundAt">When it was logged.</param>
/// <param name="RunId">The map.</param>
/// <param name="AreaName">The map's name, or empty when the log no longer shows it.</param>
/// <param name="ItemId">The item on the exchange, or null when it is not traded there.</param>
/// <param name="ThenDivine">What it was worth the day it dropped, when known.</param>
/// <param name="NowDivine">What it is worth now, when known.</param>
[ReadModel]
public record LoggedDrop(
    Guid Id, string Name, string Title, int Count, DateTimeOffset FoundAt, string RunId, string AreaName, string? ItemId, double? ThenDivine, double? NowDivine)
{
    /// <summary>Every drop, the latest first.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>The drops, again after every change.</returns>
    public static ISubject<IEnumerable<LoggedDrop>> AllDrops(IReadModels models) =>
        DropBook.Observe(models).Select(book => book.Drops.AsEnumerable()).AsLiveQuery();

    internal static LoggedDrop From(Drop drop, DropRun? run, LaterPrices? prices)
    {
        var priced = prices?.Of(drop.Item);
        return new(
            drop.Id.Value, CountedAs(drop.Item), drop.Item.Name, drop.Item.Stack, drop.FoundAt, drop.RunId, run?.AreaName ?? string.Empty, priced?.ItemId,
            priced is null ? null : drop.Item.Stack * prices!.At(priced.ItemId, run?.EndedAt ?? drop.FoundAt), drop.Item.Stack * priced?.Divine);
    }

    // The game makes up a name for every rare item, so those only add up by their base.
    static string CountedAs(ItemText item) => item.Rarity is "Rare" or "Magic" ? $"{item.Rarity} {(item.Base.Length > 0 ? item.Base : item.Name)}" : item.Name;
}
