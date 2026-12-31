using ExileAlmanac.Market.Prices.Collecting;

namespace ExileAlmanac.Market.Exchange;

/// <summary>One item given for another during one hour, seen from the side of the item.</summary>
/// <param name="At">When the hour ended.</param>
/// <param name="Item">What was sold.</param>
/// <param name="Payment">What it was paid with.</param>
/// <param name="Count">How many were sold.</param>
/// <param name="Amount">How much was paid.</param>
/// <param name="OnOffer">The most of the item that was on offer for this payment.</param>
/// <param name="LowestRate">The least paid for one, or 0 without trade.</param>
/// <param name="HighestRate">The most paid for one, or 0 without trade.</param>
internal record Swap(DateTimeOffset At, string Item, string Payment, double Count, double Amount, double OnOffer, double LowestRate, double HighestRate);

/// <summary>How fast an item trades.</summary>
/// <param name="DivineEach">The average price in Divine Orbs.</param>
/// <param name="CountPerHour">How many were sold per hour.</param>
/// <param name="DivinePerHour">The value in Divine Orbs sold per hour.</param>
/// <param name="OnOffer">How many were on offer in the latest hour.</param>
/// <param name="HoursOnOffer">How many hours of trade that is.</param>
internal record Pace(double DivineEach, double CountPerHour, double DivinePerHour, double OnOffer, double HoursOnOffer);

/// <summary>The last day on the exchange, with what every payment was worth in Divine Orbs.</summary>
internal class ExchangeDay
{
    static readonly string[] _orbs = [Goods.Exalted, Goods.Chaos];
    readonly Dictionary<(DateTimeOffset At, string Orb), double> _orbWorth = [];
    readonly Dictionary<string, double> _otherWorth = [];

    /// <summary>Initializes a new instance of the <see cref="ExchangeDay"/> class.</summary>
    /// <param name="hours">The hours, oldest first.</param>
    public ExchangeDay(ExchangeHour[] hours)
    {
        Hours = hours;
        Swaps = [.. hours.SelectMany(hour => hour.Pairs.SelectMany(pair => BothSides(hour.At, pair)))];

        // Exalted and Chaos Orbs move during a day, so they are valued per hour, by their own trade against Divine Orbs.
        // An hour without such trade keeps the value of the hour before.
        var direct = Swaps.Where(swap => swap is { Payment: Goods.Divine, Count: > 0, Amount: > 0 } && _orbs.Contains(swap.Item))
            .ToDictionary(swap => (swap.At, swap.Item), swap => swap.Amount / swap.Count);
        foreach (var orb in _orbs)
        {
            var worth = 0d;
            foreach (var at in hours.Select(hour => hour.At))
            {
                worth = direct.GetValueOrDefault((at, orb), worth);
                if (worth > 0)
                    _orbWorth[(at, orb)] = worth;
            }
        }

        // Any other payment is valued by its own trade over the whole day, and only when there was enough of it.
        _otherWorth = Swaps.Where(swap => swap.Count > 0 && IsOrb(swap.Payment) && !IsOrb(swap.Item)).GroupBy(swap => swap.Item)
            .Select(item => (Id: item.Key, Paid: item.Sum(swap => ValueOf(swap) ?? 0), Count: item.Where(swap => ValueOf(swap) is not null).Sum(swap => swap.Count)))
            .Where(item => item.Paid >= ExchangeTape.EnoughTraded).ToDictionary(item => item.Id, item => item.Paid / item.Count);
    }

    /// <summary>Gets the hours, oldest first.</summary>
    public ExchangeHour[] Hours { get; }

    /// <summary>Gets every pair of every hour, from both sides.</summary>
    public Swap[] Swaps { get; }

    /// <summary>Gives what was paid, in Divine Orbs.</summary>
    /// <param name="swap">The trade.</param>
    /// <returns>The value, or null when the payment has no reliable worth.</returns>
    public double? ValueOf(Swap swap) => swap.Amount * WorthOf(swap.Payment, swap.At);

    /// <summary>Works out how fast one item trades.</summary>
    /// <param name="swaps">Its trades, the item being what is sold.</param>
    /// <returns>The pace.</returns>
    public Pace PaceOf(IReadOnlyCollection<Swap> swaps)
    {
        var valued = swaps.Select(swap => (swap.Count, Divine: ValueOf(swap))).Where(trade => trade.Count > 0 && trade.Divine > 0).ToArray();
        var (divine, count) = (valued.Sum(trade => trade.Divine ?? 0), valued.Sum(trade => trade.Count));
        var perHour = swaps.Sum(swap => swap.Count) / Hours.Length;
        var offered = swaps.Where(swap => swap.At == Hours[^1].At).Sum(swap => swap.OnOffer);
        return new(count > 0 ? divine / count : 0, perHour, divine / Hours.Length, offered, perHour > 0 ? offered / perHour : 0);
    }

    static bool IsOrb(string id) => id == Goods.Divine || _orbs.Contains(id);

    static IEnumerable<Swap> BothSides(DateTimeOffset at, ExchangePair pair) =>
    [
        new(at, pair.First, pair.Second, pair.FirstTraded, pair.SecondTraded, pair.FirstStock, pair.LowestRate, pair.HighestRate),
        new(at, pair.Second, pair.First, pair.SecondTraded, pair.FirstTraded, pair.SecondStock, Turned(pair.HighestRate), Turned(pair.LowestRate))
    ];

    static double Turned(double rate) => rate > 0 ? 1 / rate : 0;

    double? WorthOf(string payment, DateTimeOffset at) =>
        payment == Goods.Divine ? 1
        : _orbWorth.TryGetValue((at, payment), out var orb) ? orb
        : _otherWorth.TryGetValue(payment, out var other) ? other
        : null;
}
