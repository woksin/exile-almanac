using ExileAlmanac.Market.Prices.Collecting;

namespace ExileAlmanac.Market.Prices.Listing;

/// <summary>A price at a moment.</summary>
/// <param name="At">When.</param>
/// <param name="Divine">The price in Divine Orbs.</param>
public record PricePoint(DateTimeOffset At, double Divine);

/// <summary>One item with its recorded prices.</summary>
/// <param name="ItemId">The item.</param>
/// <param name="Name">Its name.</param>
/// <param name="Divine">The latest price in Divine Orbs.</param>
/// <param name="Volume">The value in Divine Orbs traded per hour, when it last moved.</param>
/// <param name="Recent">The latest moves, oldest first.</param>
/// <param name="Daily">The last price of each day, oldest first.</param>
public record PricedItem(string ItemId, string Name, double Divine, double Volume, PricePoint[] Recent, PricePoint[] Daily)
{
    /// <summary>Gives the price at a moment: the last one recorded before it, or the oldest known.</summary>
    /// <param name="at">The moment.</param>
    /// <returns>The price in Divine Orbs.</returns>
    internal double At(DateTimeOffset at) =>
        Recent.LastOrDefault(point => point.At <= at)?.Divine ?? Daily.LastOrDefault(point => point.At <= at)?.Divine ?? Daily.FirstOrDefault()?.Divine ?? Divine;
}

/// <summary>Every price of one category in one league.</summary>
/// <param name="Id">The league and category.</param>
/// <param name="League">The league.</param>
/// <param name="Category">The category.</param>
/// <param name="Items">The items.</param>
[ReadModel]
public record PriceList(string Id, string League, string Category, PricedItem[] Items)
{
    const int KeptMoves = 60;
    const int KeptDays = 400;

    public static PriceList Reduce(PricesMoved moved, PriceList? current, EventContext context)
    {
        var list = current ?? new(context.EventSourceId.Value, moved.League, moved.Category, []);
        var items = list.Items.ToDictionary(item => item.ItemId);
        foreach (var price in moved.Prices)
        {
            var before = items.GetValueOrDefault(price.ItemId);
            var point = new PricePoint(moved.MovedAt, price.Divine);
            var daily = (before?.Daily ?? []).Where(day => day.At.UtcDateTime.Date != moved.MovedAt.UtcDateTime.Date);
            items[price.ItemId] = new(
                price.ItemId, price.Name, price.Divine, price.Volume,
                [.. (before?.Recent ?? []).Append(point).TakeLast(KeptMoves)], [.. daily.Append(point).TakeLast(KeptDays)]);
        }
        return list with { Items = [.. items.Values] };
    }
}
