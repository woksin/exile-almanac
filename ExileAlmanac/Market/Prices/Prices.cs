namespace ExileAlmanac.Market.Prices;

/// <summary>Identifies the prices of one category in one league.</summary>
/// <param name="Value">The underlying identifier.</param>
public record PriceListId(string Value) : EventSourceId<string>(Value)
{
    /// <summary>Gives the identity for a league and category.</summary>
    /// <param name="league">The league.</param>
    /// <param name="category">The category.</param>
    /// <returns>The identity.</returns>
    public static PriceListId For(string league, string category) => new($"{league}|{category}");
}

/// <summary>A price seen on the market.</summary>
/// <param name="ItemId">The last part of the game's own identifier for the item.</param>
/// <param name="Name">The item's name.</param>
/// <param name="Divine">The price in Divine Orbs.</param>
/// <param name="Volume">The value in Divine Orbs traded per hour.</param>
public record SeenPrice(string ItemId, string Name, double Divine, double Volume);
