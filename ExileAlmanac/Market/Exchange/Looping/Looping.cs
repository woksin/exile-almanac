using ExileAlmanac.Market.Prices.Collecting;

namespace ExileAlmanac.Market.Exchange.Looping;

/// <summary>One conversion of a loop.</summary>
/// <param name="Id">What you have after it.</param>
/// <param name="Name">Its name.</param>
/// <param name="Amount">How many you have after it, having started the loop with one.</param>
public record LoopStep(string Id, string Name, double Amount);

/// <summary>Three conversions that lead back to the start, at the average rates of the latest finished hour.</summary>
/// <param name="StartId">What the loop starts and ends with.</param>
/// <param name="StartName">Its name.</param>
/// <param name="Steps">The three conversions; the last gives what one became.</param>
/// <param name="ThinnestDivine">The value in Divine Orbs traded that hour in the conversion with the least trade.</param>
/// <param name="HoursAbove">How many of the last day's hours ended above one.</param>
/// <param name="HoursSeen">How many of the last day's hours had enough trade in all three.</param>
[ReadModel]
public record ConversionLoop(string StartId, string StartName, LoopStep[] Steps, double ThinnestDivine, int HoursAbove, int HoursSeen)
{
    /// <summary>The value in Divine Orbs that must change hands in an hour, in each conversion, for a loop to count.</summary>
    internal const double LeastTraded = 100;

    const int Shown = 12;
    static readonly string[] _startsWith = [Goods.Divine, Goods.Exalted, Goods.Chaos];

    /// <summary>The loops that ended above one in the latest finished hour, the highest first.</summary>
    /// <param name="board">What the collector last saw.</param>
    /// <returns>The loops, again after every hour.</returns>
    public static ISubject<IEnumerable<ConversionLoop>> LoopsAboveOne(PriceBoard board) =>
        board.Hours.Select(hours => From(new(hours))).AsLiveQuery();

    internal static IEnumerable<ConversionLoop> From(ExchangeDay day)
    {
        if (day.Hours.Length == 0)
            return [];

        var swaps = day.Swaps.ToLookup(swap => swap.At);
        var hours = day.Hours.Select(hour => Conversions(day, swaps[hour.At])).ToArray();
        return
        [
            .. Triangles(hours[^1])
                .Select(loop => (Loop: loop, Seen: hours.Select(hour => Outcome(hour, loop)).Where(outcome => outcome > 0).ToArray()))
                .Where(found => found.Seen[^1] > 1 && found.Seen.Length * 2 >= hours.Length)
                .OrderByDescending(found => found.Seen[^1]).Take(Shown)
                .Select(found => Describe(hours[^1], found.Loop, found.Seen))
        ];
    }

    static Dictionary<(string From, string To), (double Rate, double Divine)> Conversions(ExchangeDay day, IEnumerable<Swap> swaps) =>
        swaps.Where(swap => swap is { Count: > 0, Amount: > 0 }).Select(swap => (Swap: swap, Divine: Value(day, swap))).Where(trade => trade.Divine >= LeastTraded)
            .ToDictionary(trade => (trade.Swap.Item, trade.Swap.Payment), trade => (trade.Swap.Amount / trade.Swap.Count, trade.Divine));

    // Both directions of a pair are one trade, so they get the lower of the two values.
    static double Value(ExchangeDay day, Swap swap)
    {
        var (paid, sold) = (day.ValueOf(swap) ?? 0, day.ValueOf(swap with { Item = swap.Payment, Payment = swap.Item, Count = swap.Amount, Amount = swap.Count }) ?? 0);
        return Math.Min(paid, sold);
    }

    static IEnumerable<string[]> Triangles(Dictionary<(string From, string To), (double Rate, double Divine)> hour)
    {
        var next = hour.Keys.ToLookup(pair => pair.From, pair => pair.To);
        return from pair in hour.Keys
               where string.CompareOrdinal(pair.From, pair.To) < 0
               from third in next[pair.To]
               where string.CompareOrdinal(pair.From, third) < 0 && hour.ContainsKey((third, pair.From))
               select StartWell([pair.From, pair.To, third]);
    }

    static string[] StartWell(string[] loop)
    {
        var start = Math.Max(0, Array.IndexOf(loop, _startsWith.FirstOrDefault(loop.Contains) ?? loop[0]));
        return [.. loop[start..], .. loop[..start]];
    }

    static double Outcome(Dictionary<(string From, string To), (double Rate, double Divine)> hour, string[] loop) =>
        hour.GetValueOrDefault((loop[0], loop[1])).Rate * hour.GetValueOrDefault((loop[1], loop[2])).Rate * hour.GetValueOrDefault((loop[2], loop[0])).Rate;

    static ConversionLoop Describe(Dictionary<(string From, string To), (double Rate, double Divine)> hour, string[] loop, double[] outcomes)
    {
        var (first, second, third) = (hour[(loop[0], loop[1])], hour[(loop[1], loop[2])], hour[(loop[2], loop[0])]);
        return new(
            loop[0], Goods.Find(loop[0]).Name,
            [Step(loop[1], first.Rate), Step(loop[2], first.Rate * second.Rate), Step(loop[0], outcomes[^1])],
            Math.Min(first.Divine, Math.Min(second.Divine, third.Divine)), outcomes.Count(outcome => outcome > 1), outcomes.Length);
    }

    static LoopStep Step(string id, double amount) => new(id, Goods.Find(id).Name, amount);
}
