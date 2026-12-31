using ExileAlmanac.Atlas.Drops.Listing;
using ExileAlmanac.Atlas.Drops.Maps;
using ExileAlmanac.Atlas.Runs.Listing;
using ExileAlmanac.Atlas.Strategies.Listing;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Characters.Listing;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Journal.Sessions.Listing;
using ExileAlmanac.Market.Prices.Listing;
using ExileAlmanac.Vault.Hindsight;

namespace ExileAlmanac.Atlas.Drops;

/// <summary>
/// Every map beside every logged drop. A rate needs to know which maps would have shown a drop had there been one. Counting
/// every map takes "not logged" for "nothing dropped", and counting only maps with a drop leaves out the empty ones. So the
/// player says when logging starts and stops, before knowing what will drop, and the whole maps in between are what counts.
/// </summary>
/// <param name="Runs">The maps, the one played last first.</param>
/// <param name="Drops">The drops, the latest first.</param>
/// <param name="Prices">What things cost, per league.</param>
internal record DropBook(DropRun[] Runs, LoggedDrop[] Drops, Dictionary<string, LaterPrices> Prices)
{
    /// <summary>Observes the book.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>The book, again after every change.</returns>
    public static IObservable<DropBook> Observe(IReadModels models) => Timeline.Observe(models).CombineLatest(
        models.Observe<Strategy>(), models.Observe<DropLog>(), models.Observe<DropMark>(), models.Observe<Drop>(), models.Observe<PriceList>(), Build);

    /// <summary>Puts the book together.</summary>
    /// <param name="visits">The visits, oldest first.</param>
    /// <param name="strategies">Every strategy.</param>
    /// <param name="logs">The drop log, when logging was ever started.</param>
    /// <param name="marks">The maps left out.</param>
    /// <param name="drops">The drops.</param>
    /// <param name="lists">The prices.</param>
    /// <returns>The book.</returns>
    public static DropBook Build(
        Visit[] visits, IEnumerable<Strategy> strategies, IEnumerable<DropLog> logs, IEnumerable<DropMark> marks, IEnumerable<Drop> drops, IEnumerable<PriceList> lists)
    {
        var log = logs.FirstOrDefault();
        var leftOut = marks.Where(mark => mark.LeftOut).Select(mark => mark.Id.Value).ToHashSet(StringComparer.Ordinal);
        var stillIn = visits.Length > 0 && visits[^1].Area.Kind == AreaKind.Map ? visits[^1].LeftAt : (DateTimeOffset?)null;
        Drop[] all = [.. drops];
        var found = all.CountBy(drop => drop.RunId).ToDictionary();
        DropRun[] runs =
        [
            .. MapRun.Build(visits, [], strategies, []).OrderByDescending(run => run.EndedAt).Select(run => new DropRun(
                run.Id, run.AreaName, run.StartedAt, run.EndedAt, run.StrategyId, run.Strategy, found.GetValueOrDefault(run.Id),
                Stand(run, log, leftOut, run.EndedAt == stillIn)))
        ];
        var prices = lists.GroupBy(list => list.League).ToDictionary(league => league.Key, league => new LaterPrices(league));
        var byId = runs.ToDictionary(run => run.Id);
        return new(
            runs,
            [.. all.Select(drop => LoggedDrop.From(drop, byId.GetValueOrDefault(drop.RunId), prices.GetValueOrDefault(drop.League))).OrderByDescending(drop => drop.FoundAt)],
            prices);
    }

    /// <summary>Reads every map played so far.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>The maps.</returns>
    public static async Task<MapRun[]> Maps(IReadModels models) =>
        [.. MapRun.Build(Timeline.Build(await models.GetInstances<PlaySession>(), await models.GetInstances<ClaimedCharacter>()), [], [], [])];

    /// <summary>Finds the map the player is in, or was in last. That can be one opened before another.</summary>
    /// <param name="maps">The maps.</param>
    /// <returns>The map, or null when there is none.</returns>
    public static MapRun? Latest(IEnumerable<MapRun> maps) => maps.MaxBy(run => run.EndedAt);

    static DropRunStanding Stand(MapRun run, DropLog? log, HashSet<string> leftOut, bool stillIn)
    {
        // A map that was open when logging started or stopped was only partly logged, so it does not count.
        var stretch = log?.Stretches.FirstOrDefault(stretch => run.StartedAt >= stretch.StartedAt && (stretch.StoppedAt is null || run.EndedAt <= stretch.StoppedAt));
        if (stretch is null)
            return DropRunStanding.NotLogged;
        if (leftOut.Contains(run.Id))
            return DropRunStanding.LeftOut;
        return stillIn && stretch.StoppedAt is null ? DropRunStanding.Underway : DropRunStanding.Counts;
    }
}
