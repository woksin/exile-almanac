using ExileAlmanac.Atlas.Runs.Listing;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Atlas.Bests.Pace;

/// <summary>The player's times in one map.</summary>
/// <param name="Id">The map's code.</param>
/// <param name="AreaName">The map.</param>
/// <param name="Runs">Every run of it.</param>
/// <param name="Counted">Runs whose time counts.</param>
/// <param name="FastestSeconds">The fastest of those.</param>
/// <param name="FastestLevel">The monster level of the fastest.</param>
/// <param name="FastestAt">When it was.</param>
/// <param name="MedianSeconds">The middle time.</param>
/// <param name="LatestSeconds">The latest time.</param>
/// <param name="TrendSeconds">The middle of the last three less the middle of those before; below zero is faster. Nothing with fewer than six.</param>
[ReadModel]
public record MapPace(
    string Id, string AreaName, int Runs, int Counted, int? FastestSeconds, int FastestLevel, DateTimeOffset? FastestAt, int? MedianSeconds, int? LatestSeconds, int? TrendSeconds)
{
    const int Recent = 3;

    /// <summary>The times in each map, most run first.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>The times, again after every change.</returns>
    public static ISubject<IEnumerable<MapPace>> PacePerMap(IReadModels models) =>
        Timeline.Observe(models).CombineLatest(models.Observe<TimeMark>(), (visits, marks) => Build(MapRun.Build(visits, [], [], marks))).AsLiveQuery();

    internal static IEnumerable<MapPace> Build(IEnumerable<MapRun> runs) =>
        [.. runs.GroupBy(run => run.AreaCode).Select(map => Measure([.. map.OrderBy(run => run.StartedAt)])).OrderByDescending(map => map.Runs).ThenBy(map => map.AreaName, StringComparer.Ordinal)];

    static MapPace Measure(MapRun[] runs)
    {
        MapRun[] counted = [.. runs.Where(run => run.Standing.MayBeBest())];
        var fastest = counted.MinBy(run => run.Seconds);
        int[] times = [.. counted.Select(run => run.Seconds)];
        return new(
            runs[0].AreaCode, runs[0].AreaName, runs.Length, counted.Length, fastest?.Seconds, fastest?.AreaLevel ?? 0, fastest?.StartedAt,
            TimeRules.Median(times), times.Length == 0 ? null : times[^1],
            times.Length < 2 * Recent ? null : TimeRules.Median(times[^Recent..]) - TimeRules.Median(times[..^Recent]));
    }
}
