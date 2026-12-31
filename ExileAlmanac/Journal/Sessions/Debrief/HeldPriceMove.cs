using ExileAlmanac.Market.Prices.Listing;
using ExileAlmanac.Vault.Worth.Listing;

namespace ExileAlmanac.Journal.Sessions.Debrief;

/// <summary>A recorded market move while playing, for an item in the last vault count at that time.</summary>
public record HeldPriceMove(string ItemId, string Name, DateTimeOffset At, double Before, double After)
{
    const int MaxMoves = 5;

    internal static HeldPriceMove[] During(Visit[] visits, IEnumerable<PriceList> lists, VaultCount[] counts)
    {
        // A move must be inside a stay, not just between the first and last login of a week.
        var stays = visits.Where(visit => visit.LeftAt > visit.EnteredAt).ToArray();
        if (stays.Length == 0 || counts.Length == 0)
            return [];

        var countsInOrder = counts.OrderBy(count => count.At).ToArray();
        var end = stays.Max(visit => visit.LeftAt);
        var relevant = countsInOrder.Where(count => count.At <= end);
        var held = relevant.SelectMany(count => count.Items).Where(item => item.Count > 0).Select(item => item.ItemId).ToHashSet(StringComparer.Ordinal);
        var items = lists.SelectMany(list => list.Items).Where(item => held.Contains(item.ItemId)).DistinctBy(item => item.ItemId);
        var window = new PlayWindow(stays[0].EnteredAt, end);
        return [.. items.Select(item => LargestMove(item, stays, countsInOrder, window)).OfType<HeldPriceMove>()
            .OrderByDescending(Magnitude).Take(MaxMoves)];
    }

    static HeldPriceMove? LargestMove(PricedItem item, Visit[] stays, VaultCount[] counts, PlayWindow window)
    {
        var points = item.Recent.Concat(item.Daily).DistinctBy(point => point.At).OrderBy(point => point.At).ToArray();
        return points.Zip(points.Skip(1))
            .Where(pair => pair.Second.At >= window.Start && pair.Second.At <= window.End)
            .Where(pair => PriceChanged(pair.First, pair.Second))
            .Where(pair => WasPlaying(stays, pair.Second.At) && WasHeld(item.ItemId, counts, pair.Second.At))
            .Select(pair => new HeldPriceMove(item.ItemId, item.Name, pair.Second.At, pair.First.Divine, pair.Second.Divine))
            .MaxBy(Magnitude);
    }

    static bool PriceChanged(PricePoint before, PricePoint after) => before.Divine > 0 && after.Divine > 0 && before.Divine != after.Divine;

    static bool WasPlaying(Visit[] stays, DateTimeOffset at) => stays.Any(visit => visit.EnteredAt <= at && at <= visit.LeftAt);

    static bool WasHeld(string itemId, VaultCount[] counts, DateTimeOffset at) =>
        counts.LastOrDefault(count => count.At <= at)?.Items.Any(item => item.ItemId == itemId && item.Count > 0) == true;

    static double Magnitude(HeldPriceMove move) => Math.Abs(move.After / move.Before - 1);
}
