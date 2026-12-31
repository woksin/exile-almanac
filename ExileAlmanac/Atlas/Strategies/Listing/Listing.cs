using ExileAlmanac.Atlas.Runs.Listing;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Atlas.Strategies.Listing;

/// <summary>What a strategy gave.</summary>
/// <param name="Id">The strategy.</param>
/// <param name="Name">Its name.</param>
/// <param name="Plan">What it uses.</param>
/// <param name="StartedAt">When it started.</param>
/// <param name="Running">Whether new maps still count towards it.</param>
/// <param name="Runs">How many maps were run.</param>
/// <param name="SecondsInMaps">Time inside maps.</param>
/// <param name="SecondsPlayed">Time played outside the campaign while it ran, so with hideout and town.</param>
/// <param name="Deaths">Deaths in its maps.</param>
/// <param name="RunsWithYield">How many runs have a yield noted.</param>
/// <param name="YieldDivine">What those runs gave together.</param>
[ReadModel]
public record StrategyResult(
    Guid Id, string Name, string Plan, DateTimeOffset StartedAt, bool Running, int Runs, int SecondsInMaps, int SecondsPlayed, int Deaths, int RunsWithYield, double YieldDivine)
{
    /// <summary>Every strategy with its results, newest first.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>The strategies, again after every change.</returns>
    public static ISubject<IEnumerable<StrategyResult>> StrategyResults(IReadModels models) =>
        Timeline.Observe(models).CombineLatest(models.Observe<RunNote>(), models.Observe<Strategy>(), Compare).AsLiveQuery();

    internal static IEnumerable<StrategyResult> Compare(Visit[] visits, IEnumerable<RunNote> notes, IEnumerable<Strategy> strategies)
    {
        Strategy[] all = [.. strategies];
        var runs = MapRun.Build(visits, notes, all, []).ToLookup(run => run.StrategyId);
        var played = visits.Where(visit => visit.Area.Kind != AreaKind.Campaign)
            .GroupBy(visit => Strategy.RunningAt(all, visit.EnteredAt)?.Id.Value ?? Guid.Empty)
            .ToDictionary(group => group.Key, group => (int)group.Sum(visit => visit.Duration.TotalSeconds));
        var newest = all.MaxBy(strategy => strategy.StartedAt);
        return [.. all.OrderByDescending(strategy => strategy.StartedAt).Select(strategy =>
        {
            MapRun[] own = [.. runs[strategy.Id.Value]];
            return new StrategyResult(
                strategy.Id.Value, strategy.Name, strategy.Plan, strategy.StartedAt, strategy == newest && strategy.EndedAt is null,
                own.Length, own.Sum(run => run.Seconds), played.GetValueOrDefault(strategy.Id.Value), own.Sum(run => run.Deaths),
                own.Count(run => run.HasYield), own.Sum(run => run.YieldDivine));
        })];
    }
}
