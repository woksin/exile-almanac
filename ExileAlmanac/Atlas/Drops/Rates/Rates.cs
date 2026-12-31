using ExileAlmanac.Atlas.Drops.Listing;
using ExileAlmanac.Atlas.Drops.Maps;

namespace ExileAlmanac.Atlas.Drops.Rates;

/// <summary>Which maps a rate is about.</summary>
public enum DropScope
{
    Everything = 0,
    Strategy = 1,
    Area = 2
}

/// <summary>
/// How often something dropped. It counts maps that gave at least one, not items: whether three orbs are logged as one stack or
/// one by one, or fell from the same monster, does not change it.
/// </summary>
/// <param name="Name">What dropped.</param>
/// <param name="Found">How many in all.</param>
/// <param name="MapsWith">How many of the maps gave at least one.</param>
/// <param name="Per100">Maps with it out of 100, going by what was seen.</param>
/// <param name="Low">The lower end of what the true rate may well be.</param>
/// <param name="High">The upper end.</param>
public record ItemRate(string Name, int Found, int MapsWith, double Per100, double Low, double High);

/// <summary>What the logged maps of one kind gave.</summary>
/// <param name="Id">The kind of maps.</param>
/// <param name="Scope">What they have in common.</param>
/// <param name="Name">The strategy or area, or empty for all.</param>
/// <param name="Maps">How many maps count.</param>
/// <param name="MapsNeeded">How many are needed before a rate is shown.</param>
/// <param name="Enough">Whether there are that many.</param>
/// <param name="ThenDivine">What the drops were worth the day they dropped.</param>
/// <param name="NowDivine">What they are worth now.</param>
/// <param name="Unpriced">How many drops have no known price.</param>
/// <param name="Items">Each item, the one in most maps first.</param>
[ReadModel]
public record DropRates(
    string Id, DropScope Scope, string Name, int Maps, int MapsNeeded, bool Enough, double ThenDivine, double NowDivine, int Unpriced, ItemRate[] Items)
{
    /// <summary>With fewer maps the range is so wide that a rate would only mislead: one find in 20 already means anything from 1 to 24 in 100.</summary>
    public const int FewestMaps = 20;

    /// <summary>The rates over all logged maps, then per strategy and per area; empty until a logged map counts.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>The rates, again after every change.</returns>
    public static ISubject<IEnumerable<DropRates>> RatesPerMap(IReadModels models) => DropBook.Observe(models).Select(Build).AsLiveQuery();

    internal static IEnumerable<DropRates> Build(DropBook book)
    {
        DropRun[] runs = [.. book.Runs.Where(run => run.Standing == DropRunStanding.Counts)];
        if (runs.Length == 0)
            return [];

        var drops = book.Drops.ToLookup(drop => drop.RunId);
        return
        [
            From("all", DropScope.Everything, string.Empty, runs, drops),
            .. runs.Where(run => run.Strategy.Length > 0).GroupBy(run => run.StrategyId).OrderByDescending(group => group.Count())
                .Select(group => From($"strategy:{group.Key}", DropScope.Strategy, group.First().Strategy, [.. group], drops)),
            .. runs.GroupBy(run => run.AreaName).OrderByDescending(group => group.Count()).ThenBy(group => group.Key, StringComparer.Ordinal)
                .Select(group => From($"area:{group.Key}", DropScope.Area, group.Key, [.. group], drops))
        ];
    }

    static DropRates From(string id, DropScope scope, string name, DropRun[] runs, ILookup<string, LoggedDrop> drops)
    {
        LoggedDrop[] found = [.. runs.SelectMany(run => drops[run.Id])];
        return new(
            id, scope, name, runs.Length, FewestMaps, runs.Length >= FewestMaps,
            found.Sum(drop => drop.ThenDivine ?? 0), found.Sum(drop => drop.NowDivine ?? 0), found.Count(drop => drop.NowDivine is null),
            [
                .. found.GroupBy(drop => drop.Name, StringComparer.OrdinalIgnoreCase).Select(item => Rate(item.Key, [.. item], runs.Length))
                    .OrderByDescending(item => item.MapsWith).ThenByDescending(item => item.Found).ThenBy(item => item.Name, StringComparer.Ordinal)
            ]);
    }

    static ItemRate Rate(string name, LoggedDrop[] found, int maps)
    {
        var with = found.DistinctBy(drop => drop.RunId).Count();
        var range = WilsonInterval.For(with, maps);
        return new(name, found.Sum(drop => drop.Count), with, 100d * with / maps, 100 * range.Low, 100 * range.High);
    }
}
