using ExileAlmanac.Market.Prices.Listing;
using ExileAlmanac.Vault.Sales.Listing;

namespace ExileAlmanac.Vault.Hindsight.Selling;

/// <summary>A sale beside what the same stack cost on the exchange then and later.</summary>
/// <param name="Id">The sale.</param>
/// <param name="ItemId">The item on the exchange, or null when it is not traded there.</param>
/// <param name="Name">Its name.</param>
/// <param name="Count">How many were sold.</param>
/// <param name="SoldAt">When.</param>
/// <param name="SoldDivine">What the stack went for.</param>
/// <param name="ThenDivine">What it cost on the exchange when it was sold, when known.</param>
/// <param name="WeekLaterDivine">What it cost a week later, once that week is over.</param>
/// <param name="NowDivine">What it costs now.</param>
[ReadModel]
public record SaleHindsight(
    string Id, string? ItemId, string Name, int Count, DateTimeOffset SoldAt, double SoldDivine, double? ThenDivine, double? WeekLaterDivine, double? NowDivine)
{
    static readonly string[] _neverOnTheExchange = ["Magic", "Rare", "Unique"];

    /// <summary>Every sale in a league, the latest first.</summary>
    /// <param name="league">The league.</param>
    /// <param name="models">The read models.</param>
    /// <param name="clock">The clock.</param>
    /// <returns>The sales, again after every change.</returns>
    public static ISubject<IEnumerable<SaleHindsight>> SalesInHindsight(string league, IReadModels models, TimeProvider clock) =>
        models.Observe<Sale>().CombineLatest(models.Observe<PriceList>(), (sales, prices) =>
            From(sales.Where(sale => sale.League == league), new(prices.Where(list => list.League == league)), clock.GetUtcNow())).AsLiveQuery();

    internal static IEnumerable<SaleHindsight> From(IEnumerable<Sale> sales, LaterPrices prices, DateTimeOffset now) =>
        [.. sales.Where(sale => sale is { State: SaleState.Sold, ClosedAt: not null }).OrderByDescending(sale => sale.ClosedAt).Select(sale => From(sale, sale.ClosedAt!.Value, prices, now))];

    static SaleHindsight From(Sale sale, DateTimeOffset soldAt, LaterPrices prices, DateTimeOffset now)
    {
        // A rare item can carry any name, so only its rarity says that it is not the exchange item of that name.
        var item = _neverOnTheExchange.Contains(sale.Item.Rarity) ? null : prices.Named(sale.Item.Name);
        var weekLater = soldAt.AddDays(7);
        return new(
            sale.Id.Value.ToString(), item?.ItemId, sale.Item.Name, sale.Item.Stack, soldAt, sale.SoldDivine,
            item is null ? null : sale.Item.Stack * prices.At(item.ItemId, soldAt),
            item is null || weekLater > now ? null : sale.Item.Stack * prices.At(item.ItemId, weekLater),
            sale.Item.Stack * item?.Divine);
    }
}
