using ExileAlmanac.Market.Prices.Collecting;

namespace ExileAlmanac.Market.Exchange.Trading;

/// <summary>What an item traded for against one payment over the last day.</summary>
/// <param name="Id">The payment.</param>
/// <param name="Name">Its name.</param>
/// <param name="Rate">The average paid for one.</param>
/// <param name="LowestRate">The least paid for one in the latest hour with trade.</param>
/// <param name="HighestRate">The most paid for one in the latest hour with trade.</param>
/// <param name="DivineEach">The average paid for one, in Divine Orbs.</param>
/// <param name="DivinePerHour">The value in Divine Orbs traded this way per hour.</param>
/// <param name="Share">The part of the item's trade that was paid this way.</param>
public record PaymentTrade(string Id, string Name, double Rate, double LowestRate, double HighestRate, double DivineEach, double DivinePerHour, double Share);

/// <summary>What changed hands in one hour.</summary>
/// <param name="EndedAt">When the hour ended.</param>
/// <param name="Divine">The value in Divine Orbs.</param>
public record TradedHour(DateTimeOffset EndedAt, double Divine);

/// <summary>How one item traded on the exchange over the last day.</summary>
/// <param name="Id">The item.</param>
/// <param name="Name">Its name.</param>
/// <param name="DivineEach">The average price in Divine Orbs.</param>
/// <param name="CountPerHour">How many were sold per hour.</param>
/// <param name="DivinePerHour">The value in Divine Orbs sold per hour.</param>
/// <param name="OnOffer">How many were on offer in the latest hour.</param>
/// <param name="HoursOnOffer">How many hours of trade that is.</param>
/// <param name="Payments">What it was paid with, the most used first.</param>
/// <param name="Dearest">The payment that got sellers the most, when there are two or more to compare.</param>
/// <param name="Cheapest">The payment that cost buyers the least, when there are two or more to compare.</param>
/// <param name="Day">The trade per hour, oldest first.</param>
[ReadModel]
public record ItemTrade(
    string Id, string Name, double DivineEach, double CountPerHour, double DivinePerHour, double OnOffer, double HoursOnOffer,
    PaymentTrade[] Payments, PaymentTrade? Dearest, PaymentTrade? Cheapest, TradedHour[] Day)
{
    /// <summary>The least part of an item's trade that makes a payment worth comparing. Rarely used payments are mostly odd single trades.</summary>
    internal const double ComparedShare = 0.05;

    /// <summary>The last day of one item in the followed league; empty when none was on offer.</summary>
    /// <param name="itemId">The item.</param>
    /// <param name="board">What the collector last saw.</param>
    /// <returns>At most one, again after every hour.</returns>
    public static ISubject<IEnumerable<ItemTrade>> TradeOfItem(string itemId, PriceBoard board) =>
        board.Hours.Select(hours => From(new(hours), itemId)).AsLiveQuery();

    internal static IEnumerable<ItemTrade> From(ExchangeDay day, string itemId)
    {
        var swaps = day.Swaps.Where(swap => swap.Item == itemId).ToArray();
        if (swaps.Length == 0)
            return [];

        var pace = day.PaceOf(swaps);
        var total = pace.DivinePerHour * day.Hours.Length;
        PaymentTrade[] payments = [.. swaps.Where(swap => swap.Count > 0 && day.ValueOf(swap) > 0).GroupBy(swap => swap.Payment)
            .Select(paid =>
            {
                var (count, divine) = (paid.Sum(swap => swap.Count), paid.Sum(swap => day.ValueOf(swap) ?? 0));
                var latest = paid.MaxBy(swap => swap.At)!;
                return new PaymentTrade(
                    paid.Key, Goods.Find(paid.Key).Name, paid.Sum(swap => swap.Amount) / count, latest.LowestRate, latest.HighestRate,
                    divine / count, divine / day.Hours.Length, divine / total);
            }).OrderByDescending(payment => payment.DivinePerHour)];

        // Every payment is measured in Divine Orbs, so for the Divine Orb itself they are equal by definition.
        PaymentTrade[] compared = itemId == Goods.Divine ? []
            : [.. payments.Where(payment => payment.Share >= ComparedShare && payment.DivinePerHour * day.Hours.Length >= ExchangeTape.EnoughTraded)];
        var comparable = compared.Length > 1;
        var perHour = swaps.ToLookup(swap => swap.At);
        return
        [
            new(
                itemId, Goods.Find(itemId).Name, pace.DivineEach, pace.CountPerHour, pace.DivinePerHour, pace.OnOffer, pace.HoursOnOffer, payments,
                comparable ? compared.MaxBy(payment => payment.DivineEach) : null, comparable ? compared.MinBy(payment => payment.DivineEach) : null,
                [.. day.Hours.Select(hour => new TradedHour(hour.At, perHour[hour.At].Sum(swap => day.ValueOf(swap) ?? 0)))])
        ];
    }
}
