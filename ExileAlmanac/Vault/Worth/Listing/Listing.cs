using ExileAlmanac.Market.Prices.Listing;
using ExileAlmanac.Vault.Worth.Counting;

namespace ExileAlmanac.Vault.Worth.Listing;

/// <summary>One count of the vault.</summary>
/// <param name="At">When.</param>
/// <param name="Items">What was there.</param>
public record VaultCount(DateTimeOffset At, CountedItem[] Items);

/// <summary>Every count of the vault in one league.</summary>
/// <param name="Id">The league.</param>
/// <param name="Counts">The counts, oldest first.</param>
[ReadModel]
public record VaultLedger(VaultId Id, VaultCount[] Counts)
{
    const int KeptCounts = 400;

    public static VaultLedger Reduce(VaultCounted counted, VaultLedger? current, EventContext context) =>
        new(context.EventSourceId.Value, [.. (current?.Counts ?? []).Append(new VaultCount(counted.CountedAt, counted.Items)).OrderBy(count => count.At).TakeLast(KeptCounts)]);
}

/// <summary>What the vault was worth at one count, and why that differs from the count before.</summary>
/// <param name="At">When.</param>
/// <param name="Divine">The worth at that moment's prices.</param>
/// <param name="FromItems">How much of the change came from having more or fewer items.</param>
/// <param name="FromPrices">How much came from prices moving under what was already there.</param>
public record WorthPoint(DateTimeOffset At, double Divine, double FromItems, double FromPrices);

/// <summary>An item in the vault at today's price.</summary>
/// <param name="ItemId">The item.</param>
/// <param name="Name">Its name.</param>
/// <param name="Count">How many at the last count.</param>
/// <param name="DivineEach">What one is worth now.</param>
/// <param name="FromPrices">What the price has done to the stack since the last count.</param>
/// <param name="CountChange">How many more or fewer than the count before.</param>
public record HeldItem(string ItemId, string Name, int Count, double DivineEach, double FromPrices, int CountChange);

/// <summary>What the player's vault is worth now and over time.</summary>
/// <param name="Id">The league.</param>
/// <param name="Divine">What the last count is worth at current prices.</param>
/// <param name="SinceCount">What prices have done to it since that count.</param>
/// <param name="History">Every count.</param>
/// <param name="Items">What it holds, most valuable first.</param>
[ReadModel]
public record VaultWorth(string Id, double Divine, double SinceCount, WorthPoint[] History, HeldItem[] Items)
{
    /// <summary>The worth of one league's vault; empty until it was counted.</summary>
    /// <param name="league">The league.</param>
    /// <param name="models">The read models.</param>
    /// <returns>At most one, again after every change.</returns>
    public static ISubject<IEnumerable<VaultWorth>> WorthInLeague(string league, IReadModels models) =>
        models.Observe<VaultLedger>().CombineLatest(models.Observe<PriceList>(), (ledgers, prices) =>
            (IEnumerable<VaultWorth>)[.. ledgers.Where(ledger => ledger.Id.Value == league && ledger.Counts.Length > 0)
                .Select(ledger => Value(ledger, prices.Where(list => list.League == league)))]).AsLiveQuery();

    internal static VaultWorth Value(VaultLedger ledger, IEnumerable<PriceList> prices)
    {
        var now = prices.SelectMany(list => list.Items).DistinctBy(item => item.ItemId).ToDictionary(item => item.ItemId, item => item.Divine);
        var last = ledger.Counts[^1];
        var before = ledger.Counts.Length > 1 ? ledger.Counts[^2].Items.ToDictionary(item => item.ItemId, item => item.Count) : [];
        var held = last.Items.Where(item => item.Count > 0).Select(item =>
        {
            var each = now.GetValueOrDefault(item.ItemId, item.DivineEach);
            return new HeldItem(
                item.ItemId, item.Name, item.Count, each, item.Count * (each - item.DivineEach),
                ledger.Counts.Length > 1 ? item.Count - before.GetValueOrDefault(item.ItemId) : 0);
        }).OrderByDescending(item => item.Count * item.DivineEach).ToArray();

        return new(
            ledger.Id.Value, held.Sum(item => item.Count * item.DivineEach), held.Sum(item => item.FromPrices),
            [.. ledger.Counts.Select((count, index) => Explain(count, index == 0 ? null : ledger.Counts[index - 1]))], held);
    }

    internal static WorthPoint Explain(VaultCount count, VaultCount? previous)
    {
        var worth = count.Items.Sum(item => item.Count * item.DivineEach);
        if (previous is null)
            return new(count.At, worth, worth, 0);

        var each = count.Items.ToDictionary(item => item.ItemId, item => item.DivineEach);
        var fromPrices = previous.Items.Sum(item => item.Count * (each.GetValueOrDefault(item.ItemId, item.DivineEach) - item.DivineEach));
        return new(count.At, worth, worth - previous.Items.Sum(item => item.Count * item.DivineEach) - fromPrices, fromPrices);
    }
}
