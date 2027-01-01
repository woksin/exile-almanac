using Cratis.Chronicle;
using Cratis.Chronicle.EventSequences;
using ExileAlmanac.Atlas.Strategies.Starting;
using ExileAlmanac.Market.Prices.Listing;
using ExileAlmanac.Vault.Worth.Counting;
using ExileAlmanac.Vault.Worth.Listing;

namespace ExileAlmanac.Demo.Filling;

public sealed partial class DemoFiller
{
    async Task WriteDownEarlierCounts(DateTime moment, CancellationToken cancellationToken)
    {
        if ((await All<VaultLedger>()).Where(vault => vault.Counts.Length > 0).MaxBy(vault => vault.Counts[^1].At)
            is not { Counts: [var latest] } vault)
            return;

        var priced = (await All<PriceList>()).Where(list => list.League == vault.Id.Value).SelectMany(list => list.Items)
            .DistinctBy(item => item.ItemId).ToDictionary(item => item.ItemId);
        var counts = EarlierCounts(latest, new(moment), (item, at) => priced.GetValueOrDefault(item.ItemId)?.At(at) ?? item.DivineEach);
        if (counts.Length == 0)
            return;

        // Fill only the invented store, with the same fact a manual count records. Backdating lets older demo stores keep their latest count.
        cancellationToken.ThrowIfCancellationRequested();
        await using var scope = scopes.CreateAsyncScope();
        var log = scope.ServiceProvider.GetRequiredService<IEventStore>().EventLog;
        EventForEventSourceId[] events =
        [
            new(Id("strategy before").ToString(), new StrategyStarted("Quick clears", "Run past most packs and go straight for the boss.", counts.Min(count => count.CountedAt))),
            .. counts.Select(count => new EventForEventSourceId(vault.Id.Value, count))
        ];
        var result = await log.AppendMany(events);
        if (!result.IsSuccess || result.SequenceNumbers.Count() != events.Length)
            throw new InvalidOperationException("Chronicle did not save the invented stash history.");
        await Until<VaultLedger>(ledgers => ledgers.Any(ledger => ledger.Id == vault.Id && ledger.Counts.Length > 1), cancellationToken);
    }

    internal static VaultCounted[] EarlierCounts(VaultCount latest, DateTimeOffset moment, Func<CountedItem, DateTimeOffset, double> priceAt)
    {
        if (latest.Items.All(item => item.Count <= 0))
            return [];

        var anchor = moment < latest.At ? moment : latest.At;
        (int DaysAgo, double Share)[] history = [(8, 0.62), (5, 0.84), (2, 0.76)];
        return [.. history.Select(point => new VaultCounted(
            [.. latest.Items.Select(item => item with
            {
                Count = (int)Math.Round(item.Count * point.Share),
                DivineEach = priceAt(item, anchor.AddDays(-point.DaysAgo))
            })], anchor.AddDays(-point.DaysAgo)))];
    }
}
