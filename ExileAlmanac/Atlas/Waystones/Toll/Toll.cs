using ExileAlmanac.Atlas.Bests;
using ExileAlmanac.Atlas.Runs.Listing;
using ExileAlmanac.Atlas.Waystones.Opened;
using ExileAlmanac.Journal.Deaths.Patterns;

namespace ExileAlmanac.Atlas.Waystones.Toll;

/// <summary>
/// The player's maps with a modifier against their maps without it. Only finished runs with a recorded, identified
/// waystone are on either side, since the modifiers of the others are not known. The least numbers are the almanac's own choice.
/// </summary>
/// <param name="Pattern">The modifier, with # for each number.</param>
/// <param name="RunsWith">Maps with it.</param>
/// <param name="DeathsWith">Deaths in them.</param>
/// <param name="RunsWithout">Maps without it.</param>
/// <param name="DeathsWithout">Deaths in them.</param>
/// <param name="RunsNeeded">The fewest maps on each side before they are compared.</param>
/// <param name="Enough">Whether both sides have as many.</param>
/// <param name="Difference">Whether maps with a death are more common with it than chance would often give; unknown without enough maps.</param>
/// <param name="TimedRuns">Maps with it whose time can be held against the usual time in the same map without it.</param>
/// <param name="TimedRunsNeeded">The fewest of those before a time is given.</param>
/// <param name="TimePercent">The middle time as a percentage of the usual one without it, or nothing with too few.</param>
/// <param name="YieldsWith">Maps with it where the yield was noted.</param>
/// <param name="YieldWith">The average of those, in Divine Orbs, or nothing.</param>
/// <param name="YieldsWithout">Maps without it where the yield was noted.</param>
/// <param name="YieldWithout">The average of those, in Divine Orbs, or nothing.</param>
[ReadModel]
public record ModifierToll(
    string Pattern, int RunsWith, int DeathsWith, int RunsWithout, int DeathsWithout, int RunsNeeded, bool Enough, RateDifference Difference,
    int TimedRuns, int TimedRunsNeeded, int? TimePercent, int YieldsWith, double? YieldWith, int YieldsWithout, double? YieldWithout)
{
    internal const int LeastRuns = 10;
    internal const int LeastTimedRuns = 5;

    // The same as looking back asks for before a map has a usual time.
    const int LeastRunsOfMap = 3;

    /// <summary>Every modifier met: those with enough maps first, by how many more deaths a map has with it, then the rest by name.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>The modifiers, again after every change.</returns>
    public static ISubject<IEnumerable<ModifierToll>> TollOfModifiers(IReadModels models) => WaystoneUse.Observe(models, Build).AsLiveQuery();

    internal static IEnumerable<ModifierToll> Build(WaystoneUse[] uses, MapRun[] runs)
    {
        var byId = runs.Where(run => run.Standing != TimeStanding.Unfinished).ToDictionary(run => run.Id);
        KnownRun[] known =
        [
            .. uses.Where(use => use.Fate == WaystoneFate.Matched && !use.Unidentified && byId.ContainsKey(use.RunId))
                .Select(use => new KnownRun(byId[use.RunId], use.Modifiers.Select(line => WaystoneLine.Read(line).Pattern).ToHashSet(StringComparer.OrdinalIgnoreCase)))
        ];
        return
        [
            .. known.SelectMany(run => run.Patterns).Distinct(StringComparer.OrdinalIgnoreCase).Select(pattern => Of(pattern, known))
                .OrderByDescending(toll => toll.Enough).ThenByDescending(toll => toll.Enough ? toll.MoreDeathsPerRun : 0).ThenBy(toll => toll.Pattern, StringComparer.OrdinalIgnoreCase)
        ];
    }

    double MoreDeathsPerRun => ((double)DeathsWith / RunsWith) - ((double)DeathsWithout / RunsWithout);

    static ModifierToll Of(string pattern, KnownRun[] known)
    {
        MapRun[] with = [.. known.Where(run => run.Patterns.Contains(pattern)).Select(run => run.Run)];
        MapRun[] without = [.. known.Where(run => !run.Patterns.Contains(pattern)).Select(run => run.Run)];
        var enough = with.Length >= LeastRuns && without.Length >= LeastRuns;

        // Several deaths in one map often have one reason, so the test counts maps with a death and not deaths.
        var difference = enough
            ? DeathPattern.Compare(with.Count(run => run.Deaths > 0), known.Count(run => run.Run.Deaths > 0), (double)with.Length / known.Length)
            : RateDifference.Unknown;

        var usual = without.Where(run => run.Standing.MayBeBest()).GroupBy(run => run.AreaCode).Where(map => map.Count() >= LeastRunsOfMap)
            .ToDictionary(map => map.Key, map => TimeRules.Median(map.Select(run => run.Seconds))!.Value);
        int[] percents = [.. with.Where(run => run.Standing.MayBeBest() && usual.GetValueOrDefault(run.AreaCode) > 0).Select(run => (int)Math.Round(100d * run.Seconds / usual[run.AreaCode]))];
        return new(
            pattern, with.Length, with.Sum(run => run.Deaths), without.Length, without.Sum(run => run.Deaths), LeastRuns, enough, difference,
            percents.Length, LeastTimedRuns, percents.Length >= LeastTimedRuns ? TimeRules.Median(percents) : null,
            with.Count(run => run.HasYield), AverageYield(with), without.Count(run => run.HasYield), AverageYield(without));
    }

    static double? AverageYield(MapRun[] runs) => runs.Where(run => run.HasYield).Select(run => (double?)run.YieldDivine).Average();

    sealed record KnownRun(MapRun Run, HashSet<string> Patterns);
}
