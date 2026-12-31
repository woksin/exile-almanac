using ExileAlmanac.Market.Prices.Listing;
using ExileAlmanac.Vault.Worth.Listing;

namespace ExileAlmanac.Vault.Hindsight.Holding;

/// <summary>What keeping the items of one vault count did, compared with having sold them all for Divine Orbs at that moment.</summary>
/// <param name="At">When they were counted.</param>
/// <param name="Until">When they were counted next, or null for the last count, which runs until now.</param>
/// <param name="Divine">What they were worth, and so how many Divine Orbs selling would have given.</param>
/// <param name="LaterDivine">What the same items were worth at the next count.</param>
/// <param name="NowDivine">What the same items would be worth now.</param>
/// <param name="MostFrom">The item whose price did the most, or empty when nothing moved.</param>
/// <param name="MostDivine">What that item did.</param>
[ReadModel]
public record HoldingHindsight(DateTimeOffset At, DateTimeOffset? Until, double Divine, double LaterDivine, double NowDivine, string MostFrom, double MostDivine)
{
    /// <summary>Every count of a league's vault, the latest first.</summary>
    /// <param name="league">The league.</param>
    /// <param name="models">The read models.</param>
    /// <returns>The counts, again after every change.</returns>
    public static ISubject<IEnumerable<HoldingHindsight>> HoldingInHindsight(string league, IReadModels models) =>
        models.Observe<VaultLedger>().CombineLatest(models.Observe<PriceList>(), (ledgers, prices) =>
            From(ledgers.FirstOrDefault(ledger => ledger.Id.Value == league)?.Counts ?? [], new(prices.Where(list => list.League == league)))).AsLiveQuery();

    internal static IEnumerable<HoldingHindsight> From(VaultCount[] counts, LaterPrices prices) =>
        [.. counts.Select((count, index) => From(count, index + 1 < counts.Length ? counts[index + 1] : null, prices)).Reverse()];

    static HoldingHindsight From(VaultCount count, VaultCount? next, LaterPrices prices)
    {
        // The next count holds the price of everything that was there before, also of what is gone.
        var counted = next?.Items.ToDictionary(item => item.ItemId, item => item.DivineEach) ?? [];
        var held = count.Items.Where(item => item.Count > 0).Select(item =>
        {
            var now = prices.Now(item.ItemId) ?? item.DivineEach;
            var later = next is null ? now : counted.GetValueOrDefault(item.ItemId, prices.At(item.ItemId, next.At) ?? item.DivineEach);
            return (item.Name, Then: item.Count * item.DivineEach, Later: item.Count * later, Now: item.Count * now);
        }).ToArray();
        var most = held.Where(item => item.Later != item.Then).OrderByDescending(item => Math.Abs(item.Later - item.Then)).FirstOrDefault();
        return new(
            count.At, next?.At, held.Sum(item => item.Then), held.Sum(item => item.Later), held.Sum(item => item.Now), most.Name ?? string.Empty, most.Later - most.Then);
    }
}
