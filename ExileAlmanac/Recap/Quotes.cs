using ExileAlmanac.Market.Prices.Collecting;
using ExileAlmanac.Market.Prices.Listing;

namespace ExileAlmanac.Recap;

/// <summary>
/// Prices as a story tells them. Everything is recorded in Divine Orbs, so a Divine Orb would always be worth 1; it is
/// quoted in Exalted Orbs instead.
/// </summary>
public static class Quotes
{
    /// <summary>Gives every recorded price of an item, oldest first.</summary>
    /// <param name="lists">The price lists.</param>
    /// <param name="league">The league.</param>
    /// <param name="itemId">The item.</param>
    /// <returns>The prices in Divine Orbs, or in Exalted Orbs for the Divine Orb.</returns>
    public static PricePoint[] History(IEnumerable<PriceList> lists, string league, string itemId)
    {
        var inExalted = itemId == Goods.Divine;
        var recorded = inExalted ? Goods.Exalted : itemId;
        var item = lists.Where(list => list.League == league).SelectMany(list => list.Items).FirstOrDefault(item => item.ItemId == recorded);
        return item is null ? [] : [.. item.Daily.Concat(item.Recent).Where(point => point.Divine > 0).DistinctBy(point => point.At).OrderBy(point => point.At)
            .Select(point => inExalted ? point with { Divine = 1 / point.Divine } : point)];
    }

    /// <summary>Gives the price at a moment.</summary>
    /// <param name="history">The prices, oldest first.</param>
    /// <param name="at">The moment.</param>
    /// <returns>The last price recorded by then, or 0 when there was none.</returns>
    public static double At(PricePoint[] history, DateTimeOffset at) => history.LastOrDefault(point => point.At <= at)?.Divine ?? 0;
}
