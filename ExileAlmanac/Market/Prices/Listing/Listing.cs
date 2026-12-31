namespace ExileAlmanac.Market.Prices.Listing;

/// <summary>One line of the price board.</summary>
/// <param name="Id">The item.</param>
/// <param name="Category">Its category.</param>
/// <param name="Name">Its name.</param>
/// <param name="Divine">The price in Divine Orbs.</param>
/// <param name="Volume">The value in Divine Orbs traded per hour.</param>
/// <param name="DayChange">The relative change over a day.</param>
/// <param name="WeekChange">The relative change over a week.</param>
/// <param name="Week">Daily prices of the past week, oldest first, the latest last.</param>
[ReadModel]
public record PriceLine(string Id, string Category, string Name, double Divine, double Volume, double DayChange, double WeekChange, double[] Week)
{
    /// <summary>Every price in a league, dearest first.</summary>
    /// <param name="league">The league.</param>
    /// <param name="models">The read models.</param>
    /// <param name="clock">The clock.</param>
    /// <returns>The prices, again after every change.</returns>
    public static ISubject<IEnumerable<PriceLine>> PricesInLeague(string league, IReadModels models, TimeProvider clock) =>
        models.Observe<PriceList>().Select(lists => From(lists.Where(list => list.League == league), clock.GetUtcNow())).AsLiveQuery();

    internal static IEnumerable<PriceLine> From(IEnumerable<PriceList> lists, DateTimeOffset now) =>
        [.. lists.SelectMany(list => list.Items.Select(item => From(list.Category, item, now))).OrderByDescending(line => line.Divine)];

    static PriceLine From(string category, PricedItem item, DateTimeOffset now) => new(
        item.ItemId, category, item.Name, item.Divine, item.Volume,
        Change(item.At(now.AddDays(-1)), item.Divine), Change(item.At(now.AddDays(-7)), item.Divine),
        [.. Enumerable.Range(0, 7).Select(day => item.At(now.AddDays(day - 7))), item.Divine]);

    static double Change(double before, double now) => before > 0 ? (now / before) - 1 : 0;
}

/// <summary>The recorded history of one item.</summary>
/// <param name="Id">The item.</param>
/// <param name="Category">Its category.</param>
/// <param name="Name">Its name.</param>
/// <param name="Divine">The latest price.</param>
/// <param name="Volume">The value in Divine Orbs traded per hour.</param>
/// <param name="Recent">The latest moves.</param>
/// <param name="Daily">The last price of each day.</param>
[ReadModel]
public record PriceHistory(string Id, string Category, string Name, double Divine, double Volume, PricePoint[] Recent, PricePoint[] Daily)
{
    /// <summary>The history of one item; empty when it has none.</summary>
    /// <param name="league">The league.</param>
    /// <param name="itemId">The item.</param>
    /// <param name="models">The read models.</param>
    /// <returns>At most one, again after every change.</returns>
    public static ISubject<IEnumerable<PriceHistory>> HistoryOfItem(string league, string itemId, IReadModels models) =>
        models.Observe<PriceList>().Select(lists => (IEnumerable<PriceHistory>)[.. lists.Where(list => list.League == league)
            .SelectMany(list => list.Items.Where(item => item.ItemId == itemId)
                .Select(item => new PriceHistory(item.ItemId, list.Category, item.Name, item.Divine, item.Volume, item.Recent, item.Daily)))
            .Take(1)]).AsLiveQuery();
}
