using ExileAlmanac.Market.Prices.Listing;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Vault.Hindsight;

/// <summary>Looks up what items of one league cost at other moments.</summary>
/// <param name="lists">The price lists of the league.</param>
internal class LaterPrices(IEnumerable<PriceList> lists)
{
    static readonly string[] _neverOnTheExchange = ["Magic", "Rare", "Unique"];

    readonly Dictionary<string, PricedItem> _items = lists.SelectMany(list => list.Items).DistinctBy(item => item.ItemId).ToDictionary(item => item.ItemId);

    /// <summary>Finds an item by its name, which is all a copied item tells.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The item, or null when it is not on the exchange.</returns>
    public PricedItem? Named(string name) => _items.Values.FirstOrDefault(item => item.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    /// <summary>Finds a copied item. A rare item can carry any name, so only its rarity says that it is not the exchange item of that name.</summary>
    /// <param name="item">The copied item.</param>
    /// <returns>The item, or null when it is not on the exchange.</returns>
    public PricedItem? Of(ItemText item) => _neverOnTheExchange.Contains(item.Rarity) ? null : Named(item.Name);

    /// <summary>Gives what one is worth now.</summary>
    /// <param name="itemId">The item.</param>
    /// <returns>The latest price, or null when there is none.</returns>
    public double? Now(string itemId) => _items.GetValueOrDefault(itemId)?.Divine;

    /// <summary>Gives what one was worth at a moment.</summary>
    /// <param name="itemId">The item.</param>
    /// <param name="at">The moment.</param>
    /// <returns>The last price recorded by then, or null when the history starts later.</returns>
    public double? At(string itemId, DateTimeOffset at) =>
        _items.GetValueOrDefault(itemId) is { } item && item.Recent.Concat(item.Daily).Any(point => point.At <= at) ? item.At(at) : null;
}
