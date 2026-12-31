using ExileAlmanac.Market.Prices.Collecting;

namespace ExileAlmanac.Market.Exchange.Busiest;

/// <summary>One of the most traded items of the last day.</summary>
/// <param name="Id">The item.</param>
/// <param name="Name">Its name.</param>
/// <param name="DivineEach">The average price in Divine Orbs.</param>
/// <param name="DivinePerHour">The value in Divine Orbs sold per hour.</param>
/// <param name="HoursOnOffer">How many hours of trade were on offer in the latest hour.</param>
[ReadModel]
public record BusyItem(string Id, string Name, double DivineEach, double DivinePerHour, double HoursOnOffer)
{
    const int Shown = 25;

    /// <summary>The items with the most trade in the followed league, by value.</summary>
    /// <param name="board">What the collector last saw.</param>
    /// <returns>The items, again after every hour.</returns>
    public static ISubject<IEnumerable<BusyItem>> BusiestItems(PriceBoard board) =>
        board.Hours.Select(hours => From(new(hours))).AsLiveQuery();

    static IEnumerable<BusyItem> From(ExchangeDay day) =>
        [.. day.Swaps.GroupBy(swap => swap.Item).Select(item => (item.Key, Pace: day.PaceOf([.. item])))
            .Where(item => item.Pace.DivinePerHour > 0).OrderByDescending(item => item.Pace.DivinePerHour).Take(Shown)
            .Select(item => new BusyItem(item.Key, Goods.Find(item.Key).Name, item.Pace.DivineEach, item.Pace.DivinePerHour, item.Pace.HoursOnOffer))];
}
