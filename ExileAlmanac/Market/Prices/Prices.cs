namespace ExileAlmanac.Market.Prices;

/// <summary>Identifies the prices of one category in one league.</summary>
/// <param name="Value">The underlying identifier.</param>
public record PriceListId(string Value) : EventSourceId<string>(Value)
{
    /// <summary>Gives the identity for a league and category.</summary>
    /// <param name="league">The league.</param>
    /// <param name="category">The category, as poe.ninja names it.</param>
    /// <returns>The identity.</returns>
    public static PriceListId For(string league, string category) => new($"{league}|{category}");
}

/// <summary>A price seen on the market.</summary>
/// <param name="ItemId">The item, as poe.ninja identifies it.</param>
/// <param name="Name">The item's name.</param>
/// <param name="Base">The base type of a unique, or empty.</param>
/// <param name="Divine">The price in Divine Orbs.</param>
/// <param name="Volume">Divine Orbs traded per hour, or the number of listings for a unique.</param>
public record SeenPrice(string ItemId, string Name, string Base, double Divine, double Volume);

/// <summary>An item's closing prices on the days before the almanac first saw it.</summary>
/// <param name="ItemId">The item.</param>
/// <param name="Divine">One price per day, oldest first; the last is the day before the item was first seen.</param>
public record EarlierPrices(string ItemId, double[] Divine);
