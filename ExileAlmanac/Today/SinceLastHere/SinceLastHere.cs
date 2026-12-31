using ExileAlmanac.Atlas.Bests;
using ExileAlmanac.Atlas.Runs.Listing;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Market.Prices.Collecting;
using ExileAlmanac.Market.Prices.Listing;
using ExileAlmanac.Market.Watches.Listing;
using ExileAlmanac.Recap.Capsules.Listing;
using ExileAlmanac.Vault.Sales.Listing;
using ExileAlmanac.Vault.Worth.Listing;
using ExileAlmanac.Workbench.Crafts.Listing;

namespace ExileAlmanac.Today.SinceLastHere;

/// <summary>One line of the briefing, as numbers and names. The screen writes the sentence; a number that a kind has no use for is zero.</summary>
/// <param name="Id">Tells lines apart.</param>
/// <param name="Kind">What the line is about.</param>
/// <param name="TargetId">The session or item to link to, or empty when the line is about a whole page.</param>
/// <param name="Name">The map, item or goal the line names.</param>
/// <param name="Count">Sessions, things owned, offers, crafts or capsules.</param>
/// <param name="Seconds">Time played, the new fastest time, or the usual time to sell.</param>
/// <param name="Maps">Maps run.</param>
/// <param name="Levels">Levels gained.</param>
/// <param name="Deaths">Deaths.</param>
/// <param name="Divine">The price reached, the change in Divine Orbs, the worth now or the Divine Orbs spent.</param>
/// <param name="Before">The fastest time before, the price watched for, the price each then, or the worth then.</param>
/// <param name="After">The price each now.</param>
[ReadModel]
public record BriefingLine(
    string Id, BriefingKind Kind, string TargetId = "", string Name = "", int Count = 0, int Seconds = 0, int Maps = 0, int Levels = 0, int Deaths = 0,
    double Divine = 0, double Before = 0, double After = 0)
{
    /// <summary>Observes what has happened since a moment.</summary>
    /// <param name="since">The moment, in milliseconds since 1970 in universal time.</param>
    /// <param name="league">The league whose market, vault, sales and crafts to look at.</param>
    /// <param name="models">The read models.</param>
    /// <param name="clock">Tells the time.</param>
    /// <returns>At most six lines, most interesting first.</returns>
    public static ISubject<IEnumerable<BriefingLine>> SinceLastHere(long since, string league, IReadModels models, TimeProvider clock) =>
        Timeline.Observe(models).CombineLatest(
            models.Observe<TimeMark>(), models.Observe<PriceWatch>(), models.Observe<PriceList>(), models.Observe<VaultLedger>(),
            models.Observe<Sale>(), models.Observe<Craft>(), models.Observe<SealedCapsule>(), Observable.Interval(TimeSpan.FromMinutes(1)).StartWith(0),
            (visits, marks, watches, lists, ledgers, sales, crafts, capsules, _) => (IEnumerable<BriefingLine>)Briefing.Write(
                new(visits, [.. marks], [.. watches], [.. lists], [.. ledgers], [.. sales], [.. crafts], [.. capsules]),
                DateTimeOffset.FromUnixTimeMilliseconds(since), league, clock.GetUtcNow())).AsLiveQuery();
}

/// <summary>Everything the briefing is worked out from.</summary>
/// <param name="Visits">What was played.</param>
/// <param name="Marks">The player's word on map times.</param>
/// <param name="Watches">Watched prices.</param>
/// <param name="Prices">Recorded prices.</param>
/// <param name="Ledgers">Vault counts.</param>
/// <param name="Sales">Offers and sales.</param>
/// <param name="Crafts">Crafts.</param>
/// <param name="Capsules">Time capsules.</param>
public record Records(
    Visit[] Visits, TimeMark[] Marks, PriceWatch[] Watches, PriceList[] Prices, VaultLedger[] Ledgers, Sale[] Sales, Craft[] Crafts, SealedCapsule[] Capsules);

/// <summary>Works the briefing out of what is recorded.</summary>
public static class Briefing
{
    // The almanac's own cut-offs: less than this is not worth a line.
    const double SmallestChange = 0.1;
    const int ShortestPlay = 60;
    const int SalesForAUsualTime = 3;
    const int ShortestWait = 60;

    /// <summary>Writes the briefing.</summary>
    /// <param name="records">What is recorded.</param>
    /// <param name="since">When the player was last here.</param>
    /// <param name="league">The league to look at.</param>
    /// <param name="now">The time now.</param>
    /// <returns>The lines, or none when there is nothing to say.</returns>
    public static BriefingLine[] Write(Records records, DateTimeOffset since, string league, DateTimeOffset now) => Ordering.Choose(
    [
        .. Watches(records, since, league),
        .. Capsules(records, since, now),
        .. FastestTimes(records, since),
        .. Played(records, since),
        .. Market(records, since, league),
        .. WaitingSales(records, league, now),
        .. OpenCrafts(records, league)
    ]);

    static IEnumerable<BriefingLine> Watches(Records records, DateTimeOffset since, string league) =>
        records.Watches.Where(watch => !watch.Dropped && watch.League == league && watch.ReachedAt > since)
            .OrderByDescending(watch => watch.ReachedAt)
            .Select(watch => new BriefingLine(
                $"watch:{watch.Id.Value}", BriefingKind.WatchReached, watch.ItemId, watch.ItemName, Divine: watch.ReachedDivine, Before: watch.Divine));

    static IEnumerable<BriefingLine> Capsules(Records records, DateTimeOffset since, DateTimeOffset now)
    {
        var ready = records.Capsules.Count(capsule => capsule.OpenedAt is null && capsule.ReadyAt(records.Visits, records.Prices, now) > since);
        return ready == 0 ? [] : [new("capsules", BriefingKind.CapsuleReady, Count: ready)];
    }

    // A first time in a map is not a faster one, so there has to be an earlier time that counts.
    static IEnumerable<BriefingLine> FastestTimes(Records records, DateTimeOffset since) =>
        MapRun.Build(records.Visits, [], [], records.Marks)
            .Where(run => run.Standing.MayBeBest())
            .GroupBy(run => run.AreaCode)
            .Select(map => (
                Now: map.MinBy(run => run.Seconds)!,
                Before: map.Where(run => run.EndedAt <= since).Select(run => (int?)run.Seconds).Min()))
            .Where(map => map.Now.EndedAt > since && map.Now.Seconds < map.Before)
            .OrderByDescending(map => (double)(map.Before!.Value - map.Now.Seconds) / map.Before.Value)
            .Select(map => new BriefingLine(
                $"fastest:{map.Now.AreaCode}", BriefingKind.FastestTime, Name: map.Now.AreaName, Seconds: map.Now.Seconds, Before: map.Before!.Value));

    static IEnumerable<BriefingLine> Played(Records records, DateTimeOffset since)
    {
        Visit[] visits = [.. records.Visits.Where(visit => visit.LeftAt > since)];
        var seconds = (int)visits.Sum(visit => (visit.LeftAt - (visit.EnteredAt > since ? visit.EnteredAt : since)).TotalSeconds);
        var levels = visits.Sum(visit => visit.Levels.Count(level => level.At > since));
        var deaths = visits.Sum(visit => visit.Deaths.Count(death => death > since));
        if (seconds < ShortestPlay && levels == 0 && deaths == 0)
            return [];

        var sessions = visits.Select(visit => visit.SessionId.Value).Distinct().ToArray();
        return
        [
            new(
                "played", BriefingKind.Played, sessions.Length == 1 ? sessions[0].ToString() : string.Empty, Count: sessions.Length, Seconds: seconds,
                Maps: MapRun.Build(records.Visits, [], [], []).Count(run => run.StartedAt > since), Levels: levels, Deaths: deaths)
        ];
    }

    // What the player owns according to the last count: its price moves since then, and what it is all worth now against then.
    static IEnumerable<BriefingLine> Market(Records records, DateTimeOffset since, string league)
    {
        var ledger = records.Ledgers.FirstOrDefault(ledger => ledger.Id.Value == league && ledger.Counts.Length > 0);
        if (ledger is null)
            return [];

        PriceList[] lists = [.. records.Prices.Where(list => list.League == league)];
        var priced = lists.SelectMany(list => list.Items).DistinctBy(item => item.ItemId).ToDictionary(item => item.ItemId);
        var worth = VaultWorth.Value(ledger, lists);

        // Divine Orbs are the measure, so they never move. Without a price recorded by then there is nothing to compare with.
        var moved = worth.Items
            .Where(held => held.ItemId != Goods.Divine && priced.TryGetValue(held.ItemId, out var item) && item.Recent.Concat(item.Daily).Any(point => point.At <= since))
            .Select(held => (Held: held, Then: priced[held.ItemId].At(since)))
            .Select(move => (move.Held, move.Then, Change: move.Held.Count * (move.Held.DivineEach - move.Then)))
            .ToArray();

        var total = moved.Sum(move => move.Change);
        return
        [
            .. moved.Where(move => Math.Abs(move.Change) >= SmallestChange).OrderByDescending(move => Math.Abs(move.Change))
                .Select(move => new BriefingLine(
                    $"price:{move.Held.ItemId}", BriefingKind.PriceMoved, move.Held.ItemId, move.Held.Name, move.Held.Count,
                    Divine: move.Change, Before: move.Then, After: move.Held.DivineEach)),
            .. Math.Abs(total) >= SmallestChange ? [new BriefingLine("worth", BriefingKind.Worth, Divine: worth.Divine, Before: worth.Divine - total)] : Array.Empty<BriefingLine>()
        ];
    }

    // The usual time is the middle one of the player's own sales, as on the Sales page.
    static IEnumerable<BriefingLine> WaitingSales(Records records, string league, DateTimeOffset now)
    {
        Sale[] sales = [.. records.Sales.Where(sale => sale.League == league)];
        TimeSpan[] took = [.. sales.Where(sale => sale is { State: SaleState.Sold, ClosedAt: not null }).Select(sale => sale.ClosedAt!.Value - sale.Asked[0].At).Order()];
        if (took.Length < SalesForAUsualTime)
            return [];

        // Sales written down after the fact take no time, and say nothing about how long selling takes.
        var usual = took[took.Length / 2];
        if (usual < TimeSpan.FromSeconds(ShortestWait))
            return [];

        Sale[] waiting = [.. sales.Where(sale => sale.State == SaleState.Offered && now - sale.Asked[0].At > usual).OrderBy(sale => sale.Asked[0].At)];
        return waiting.Length == 0
            ? []
            : [new("waiting", BriefingKind.WaitingSales, Name: waiting[0].Item.Name, Count: waiting.Length, Seconds: (int)usual.TotalSeconds)];
    }

    static IEnumerable<BriefingLine> OpenCrafts(Records records, string league)
    {
        Craft[] open = [.. records.Crafts.Where(craft => craft.League == league && craft.State == CraftState.Underway).OrderByDescending(craft => craft.StartedAt)];
        return open.Length == 0
            ? []
            : [new("crafts", BriefingKind.OpenCrafts, Name: open[0].Goal, Count: open.Length, Divine: open.Sum(craft => craft.SpentDivine))];
    }
}
