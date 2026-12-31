namespace ExileAlmanac.Market.Prices.Collecting;

/// <summary>
/// Turns exchange hours into prices. A single trade can be far off, so an item is priced over the shortest recent stretch
/// in which enough of it changed hands, at most a day back.
/// </summary>
public class ExchangeTape
{
    /// <summary>The value in Divine Orbs that must change hands before older hours are left out.</summary>
    public const double EnoughTraded = 10;

    /// <summary>The least value in Divine Orbs that says anything about a price.</summary>
    public const double LeastTraded = 0.1;

    static readonly TimeSpan _length = TimeSpan.FromDays(1);
    readonly LinkedList<PricedHour> _hours = [];

    /// <summary>Adds an hour, which must be later than the ones before it, and drops those more than a day older.</summary>
    /// <param name="hour">The hour.</param>
    public void Add(ExchangeHour hour)
    {
        _hours.AddFirst(PricedHour.From(hour));
        while (_hours.Last!.Value.At <= hour.At - _length)
            _hours.RemoveLast();
    }

    /// <summary>Prices every item that traded enough.</summary>
    /// <returns>The prices in Divine Orbs.</returns>
    public IEnumerable<SeenPrice> Prices()
    {
        if (_hours.Count == 0)
            yield break;

        foreach (var id in _hours.SelectMany(hour => hour.Trades.Keys).Distinct())
        {
            var (paid, count) = (0d, 0d);
            foreach (var hour in _hours)
            {
                if (hour.Trades.TryGetValue(id, out var trade))
                    (paid, count) = (paid + trade.Paid, count + trade.Count);
                if (paid >= EnoughTraded)
                    break;
            }
            if (paid >= LeastTraded)
                yield return new(id, Goods.Find(id).Name, id == Goods.Divine ? 1 : paid / count, _hours.Sum(hour => hour.Trades.GetValueOrDefault(id)?.Paid ?? 0) / _hours.Count);
        }
    }

    record Trade(double Paid, double Count);

    record PricedHour(DateTimeOffset At, Dictionary<string, Trade> Trades)
    {
        public static PricedHour From(ExchangeHour hour)
        {
            // The three orbs everything is paid in. Exalted and Chaos Orbs are priced by their own trade against Divine Orbs.
            var worth = new Dictionary<string, double> { [Goods.Divine] = 1 };
            foreach (var orb in (string[])[Goods.Exalted, Goods.Chaos])
            {
                var direct = hour.Pairs.Select(pair => Seen(pair, orb, Goods.Divine)).FirstOrDefault(sold => sold is { Item: > 0, Payment: > 0 });
                if (direct.Item > 0)
                    worth[orb] = direct.Payment / direct.Item;
            }

            var trades = new Dictionary<string, Trade>();
            foreach (var pair in hour.Pairs.Where(pair => pair is { FirstTraded: > 0, SecondTraded: > 0 }))
            {
                Sold(pair.First, pair.FirstTraded, pair.Second, pair.SecondTraded);
                Sold(pair.Second, pair.SecondTraded, pair.First, pair.FirstTraded);
            }
            return new(hour.At, trades);

            void Sold(string item, double count, string payment, double amount)
            {
                if (!worth.TryGetValue(payment, out var each))
                    return;
                var before = trades.GetValueOrDefault(item) ?? new(0, 0);
                trades[item] = new(before.Paid + (amount * each), before.Count + count);
            }
        }

        static (double Item, double Payment) Seen(ExchangePair pair, string item, string payment) =>
            pair.First == item && pair.Second == payment ? (pair.FirstTraded, pair.SecondTraded)
            : pair.Second == item && pair.First == payment ? (pair.SecondTraded, pair.FirstTraded)
            : (0, 0);
    }
}
