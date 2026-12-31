using ExileAlmanac.Vault.Items;
using ExileAlmanac.Vault.Sales.Offering;
using ExileAlmanac.Vault.Sales.Repricing;
using ExileAlmanac.Vault.Sales.Selling;
using ExileAlmanac.Vault.Sales.Withdrawing;

namespace ExileAlmanac.Vault.Sales.Listing;

/// <summary>What became of an offered item.</summary>
public enum SaleState
{
    Unknown = 0,
    Offered = 1,
    Sold = 2,
    Withdrawn = 3
}

/// <summary>A price asked at some time.</summary>
/// <param name="At">Since when.</param>
/// <param name="Divine">The price in Divine Orbs.</param>
public record AskingPrice(DateTimeOffset At, double Divine);

/// <summary>An item the player offered for sale.</summary>
/// <param name="Id">The sale.</param>
/// <param name="League">The league.</param>
/// <param name="Item">The item.</param>
/// <param name="State">What became of it.</param>
/// <param name="Asked">Every asking price, oldest first.</param>
/// <param name="SoldDivine">What it sold for, or 0.</param>
/// <param name="ClosedAt">When it was sold or withdrawn.</param>
[ReadModel]
public record Sale(SaleId Id, string League, ItemText Item, SaleState State, AskingPrice[] Asked, double SoldDivine, DateTimeOffset? ClosedAt)
{
    /// <summary>The sales in a league: what is on offer first, then the latest closed.</summary>
    /// <param name="league">The league.</param>
    /// <param name="models">The read models.</param>
    /// <returns>The sales, again after every change.</returns>
    public static ISubject<IEnumerable<Sale>> SalesInLeague(string league, IReadModels models) =>
        models.Observe<Sale>().Select(sales => (IEnumerable<Sale>)[.. sales.Where(sale => sale.League == league)
            .OrderBy(sale => sale.State != SaleState.Offered).ThenByDescending(sale => sale.ClosedAt ?? sale.Asked[0].At)]).AsLiveQuery();

    public static Sale Reduce(ItemOffered offered, Sale? current, EventContext context) => new(
        Guid.Parse(context.EventSourceId.Value), offered.League, offered.Item, SaleState.Offered, [new(offered.OfferedAt, offered.AskingDivine)], 0, null);

    public static Sale? Reduce(ItemRepriced repriced, Sale? current) =>
        current is null ? null : current with { Asked = [.. current.Asked, new(repriced.RepricedAt, repriced.AskingDivine)] };

    public static Sale? Reduce(ItemSold sold, Sale? current) =>
        current is null ? null : current with { State = SaleState.Sold, SoldDivine = sold.Divine, ClosedAt = sold.SoldAt };

    public static Sale? Reduce(ItemWithdrawn withdrawn, Sale? current) =>
        current is null ? null : current with { State = SaleState.Withdrawn, ClosedAt = withdrawn.WithdrawnAt };
}
