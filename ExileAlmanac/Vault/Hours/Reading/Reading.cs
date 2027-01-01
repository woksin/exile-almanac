using ExileAlmanac.Atlas.Runs.Listing;
using ExileAlmanac.Atlas.Strategies.Listing;
using ExileAlmanac.Gear.Wanted.Listing;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Characters.Listing;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Journal.Sessions.Listing;
using ExileAlmanac.Vault.Sales.Listing;
using ExileAlmanac.Vault.Worth.Listing;
using ExileAlmanac.Workbench.Crafts.Listing;

namespace ExileAlmanac.Vault.Hours.Reading;

/// <summary>The part of a stretch played while a strategy was running.</summary>
public record StrategyShare(Guid Id, string Name, double Hours, int Maps);

/// <summary>Items and play between two counts. Amounts are in Divine Orbs; missing rates are not zero.</summary>
public record CountStretch(
    string Id, DateTimeOffset From, DateTimeOffset To, double FromItems, double FromPrices, double SoldDivine, double CraftDivine,
    double? BoughtDivine, double EverythingElse, double? Hours, int? Maps, double? PerHour, double? PerMap, StrategyShare[] Strategies);

/// <summary>The observed range per hour for stretches played almost entirely under one strategy.</summary>
public record StrategyRange(Guid Id, string Name, int Stretches, int MoreCounts, double? Low, double? High);

/// <summary>What changed between counts in one league, newest first.</summary>
[ReadModel]
public record PlayedHours(string Id, CountStretch[] Stretches, StrategyRange[] StrategyRanges)
{
    /// <summary>Reads the stash and play history without recording anything.</summary>
    public static ISubject<IEnumerable<PlayedHours>> HoursInLeague(string league, IReadModels models) =>
        models.Observe<PlaySession>().CombineLatest(models.Observe<ClaimedCharacter>(), models.Observe<Strategy>(), HoursPlay.From)
            .CombineLatest(models.Observe<VaultLedger>().CombineLatest(models.Observe<Sale>(), models.Observe<Craft>(), models.Observe<WantedItem>(),
                (ledgers, sales, crafts, wishes) => new HoursLedger([.. ledgers], [.. sales], [.. crafts], [.. wishes])),
                (play, ledger) => Build(league, play, ledger)).AsLiveQuery();

    static IEnumerable<PlayedHours> Build(string league, HoursPlay play, HoursLedger ledger)
    {
        if (ledger.Ledgers.FirstOrDefault(vault => vault.Id.Value == league) is not { Counts.Length: >= 2 } vault)
            return [];

        var history = vault.Counts.OrderBy(count => count.At).ToArray();
        var money = ledger.Movements();
        var otherCounts = ledger.Ledgers.Where(other => other.Id.Value != league && other.Counts.Length > 0)
            .Select(other => (From: other.Counts.Min(count => count.At), To: other.Counts.Max(count => count.At))).ToArray();
        var stretches = history.Zip(history.Skip(1), (before, after) => (before, after)).Select((pair, index) =>
        {
            var window = new CountWindow(pair.before.At, pair.after.At);
            var otherLeague = otherCounts.Any(other => other.To > window.From && other.From <= window.To)
                || money.Any(move => move.League != league && window.Contains(move.At));
            var worth = VaultWorth.Explain(pair.after, pair.before);
            var (sales, crafts, buys) = ledger.In(window, league, money, play.Released, otherLeague);
            var activity = otherLeague ? null : play.In(window);
            var hours = activity?.Hours;
            var maps = activity?.Maps;
            var rest = worth.FromItems - sales + crafts + (buys ?? 0);
            return new CountStretch(FormattableString.Invariant($"{window.To.ToUnixTimeMilliseconds()}-{index}"), window.From, window.To,
                worth.FromItems, worth.FromPrices, sales, crafts, buys, rest, hours, maps, hours > 0 ? worth.FromItems / hours : null,
                maps > 0 ? worth.FromItems / maps : null, activity?.Strategies ?? []);
        }).Reverse().ToArray();
        return [new(league, stretches, Ranges(stretches))];
    }

    static StrategyRange[] Ranges(CountStretch[] stretches)
    {
        const int minimum = 3;
        const double nearlyAll = 0.9;
        return [.. stretches.SelectMany(stretch => stretch.Strategies.Select(share => (Share: share, Stretch: stretch)))
            .GroupBy(entry => entry.Share.Id).Select(group =>
            {
                var rates = group.Where(entry => entry.Stretch.PerHour is not null && entry.Share.Hours >= entry.Stretch.Hours * nearlyAll)
                    .Select(entry => entry.Stretch.PerHour!.Value).ToArray();
                var missing = Math.Max(0, minimum - rates.Length);
                return new StrategyRange(group.Key, group.First().Share.Name, rates.Length, missing,
                    missing == 0 ? rates.Min() : null, missing == 0 ? rates.Max() : null);
            }).OrderBy(range => range.Name, StringComparer.Ordinal).ThenBy(range => range.Id)];
    }
}

internal record CountWindow(DateTimeOffset From, DateTimeOffset To)
{
    // A transaction recorded at the closing count goes with that count, never the next one.
    internal bool Contains(DateTimeOffset at) => at > From && at <= To;

    internal double Overlap(DateTimeOffset start, DateTimeOffset end) =>
        Math.Max(0, ((end < To ? end : To) - (start > From ? start : From)).TotalHours);
}

internal record HoursLedger(VaultLedger[] Ledgers, Sale[] Sales, Craft[] Crafts, WantedItem[] Wishes)
{
    internal MoneyMoved[] Movements() =>
    [
        .. Sales.Where(sale => sale is { State: SaleState.Sold, ClosedAt: not null })
            .Select(sale => new MoneyMoved(sale.League, sale.ClosedAt!.Value, sale.SoldDivine, true)),
        .. Crafts.SelectMany(craft => craft.Steps.Select(step => new MoneyMoved(craft.League, step.At, step.Count * step.DivineEach, false))
            .Prepend(new(craft.League, craft.StartedAt, craft.BaseDivine, false)))
    ];

    internal (double Sales, double Crafts, double? Buys) In(CountWindow window, string league, MoneyMoved[] money, HashSet<string> released, bool otherLeague)
    {
        var own = money.Where(move => move.League == league && window.Contains(move.At)).ToLookup(move => move.Sale, move => move.Divine);
        // Wishes have no league. Match paid wishes by time only when no other league is in evidence.
        double? buys = otherLeague ? null : Wishes.Where(wish => wish is { ClosedAt: not null, PaidDivine: not null }
                && window.Contains(wish.ClosedAt.Value) && !released.Contains(wish.Details.Character))
            .Sum(wish => wish.PaidDivine!.Value);
        return (own[true].Sum(), own[false].Sum(), buys);
    }
}

internal record MoneyMoved(string League, DateTimeOffset At, double Divine, bool Sale);

internal record HoursActivity(double Hours, int Maps, StrategyShare[] Strategies);

internal record HoursPlay(Visit[] Visits, MapRun[] Runs, StrategyPeriod[] Periods, HashSet<string> Released)
{
    internal static HoursPlay From(IEnumerable<PlaySession> sessions, IEnumerable<ClaimedCharacter> claims, IEnumerable<Strategy> strategies)
    {
        var characters = claims.ToArray();
        var active = characters.Where(claim => !claim.Released).Select(claim => claim.Id.Value).ToHashSet(StringComparer.Ordinal);
        var released = characters.Where(claim => claim.Released).Select(claim => claim.Id.Value).ToHashSet(StringComparer.Ordinal);
        // Keep released names as boundaries in the timeline so their visits do not fall back to an active name.
        var visits = Timeline.Build(sessions, characters.Select(claim => claim with { Released = false }))
            .Where(visit => active.Contains(visit.Character)).ToArray();
        var ordered = strategies.DistinctBy(strategy => strategy.StartedAt).OrderBy(strategy => strategy.StartedAt).ToArray();
        var periods = ordered.Select((strategy, index) => StrategyPeriod.For(strategy, ordered.ElementAtOrDefault(index + 1))).ToArray();
        return new(visits, [.. MapRun.Build(visits, [], ordered, [])], periods, released);
    }

    internal HoursActivity In(CountWindow window)
    {
        var visits = Visits.Where(visit => visit.LeftAt > window.From && visit.EnteredAt < window.To).ToArray();
        var hours = visits.Sum(visit => window.Overlap(visit.EnteredAt, visit.LeftAt));
        var maps = Runs.Where(run => run.StartedAt >= window.From && run.StartedAt < window.To).ToLookup(run => run.StrategyId);
        var shares = Periods.Where(period => period.End > window.From && period.Start < window.To)
            .Select(period => new StrategyShare(period.Id, period.Name,
                visits.Where(visit => visit.Area.Kind != AreaKind.Campaign).Sum(visit => window.Overlap(
                    visit.EnteredAt > period.Start ? visit.EnteredAt : period.Start, visit.LeftAt < period.End ? visit.LeftAt : period.End)),
                maps[period.Id].Count()));
        return new(hours, maps.Sum(group => group.Count()), [.. shares.Where(share => share.Hours > 0 || share.Maps > 0).OrderByDescending(share => share.Hours)]);
    }
}

internal record StrategyPeriod(Guid Id, string Name, DateTimeOffset Start, DateTimeOffset End)
{
    internal static StrategyPeriod For(Strategy strategy, Strategy? next)
    {
        var end = strategy.EndedAt ?? DateTimeOffset.MaxValue;
        return new(strategy.Id.Value, strategy.Name, strategy.StartedAt, next is not null && next.StartedAt < end ? next.StartedAt : end);
    }
}
