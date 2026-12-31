using ExileAlmanac.Atlas.Bests;
using ExileAlmanac.Atlas.Runs.Listing;
using ExileAlmanac.Atlas.Waystones.Opened;
using ExileAlmanac.Atlas.Waystones.Toll;
using ExileAlmanac.Journal.Deaths.Patterns;

namespace ExileAlmanac.Specs.Atlas.Waystones.Toll.for_ModifierToll;

public class when_counting_with_and_without : Specification
{
    const string Life = "#% more Monster Life";
    readonly List<MapRun> _runs = [];
    readonly List<WaystoneUse> _uses = [];
    ModifierToll[] _tolls = null!;

    void Establish()
    {
        // Twelve with the modifier: six deadly, six that took 450 seconds. Twenty without, in 300 seconds each.
        for (var at = 0; at < 12; at++)
            Add(at < 6 ? 2 : 0, 450, at < 6 ? TimeStanding.Died : TimeStanding.Counts, $"{20 + at}% more Monster Life");
        for (var at = 0; at < 20; at++)
            Add(0, 300, TimeStanding.Counts, at < 3 ? ["Area is haunted"] : []);

        // None of these may count: unknown modifiers, a map still being played and a map without a waystone.
        Add(5, 900, TimeStanding.Died, "Hidden");
        _uses[^1] = _uses[^1] with { Unidentified = true };
        Add(5, 900, TimeStanding.Unfinished, "30% more Monster Life");
        Add(5, 900, TimeStanding.Died);
        _uses.RemoveAt(_uses.Count - 1);
    }

    void Because() => _tolls = [.. ModifierToll.Build([.. _uses], [.. _runs])];

    void Add(int deaths, int seconds, TimeStanding standing, params string[] modifiers)
    {
        var id = $"run {_runs.Count}";
        _runs.Add(new(id, "MapTest", "Test Map", 80, "Wayfarer", default, default, seconds, 1, deaths, 0, Guid.Empty, string.Empty, false, 0, string.Empty, standing));
        _uses.Add(new(Guid.NewGuid(), "a", "Rare", 15, false, modifiers, default, default, WaystoneFate.Matched, false, id, "Test Map"));
    }

    [Fact] void should_join_different_rolls_and_put_what_can_be_compared_first() => _tolls.Select(toll => toll.Pattern).ShouldEqual([Life, "Area is haunted"]);
    [Fact] void should_count_both_sides() => (_tolls[0].DeathsWith, _tolls[0].RunsWith, _tolls[0].DeathsWithout, _tolls[0].RunsWithout).ShouldEqual((12, 12, 0, 20));
    [Fact] void should_say_when_chance_would_seldom_give_the_difference() => _tolls[0].Difference.ShouldEqual(RateDifference.MoreOften);
    [Fact] void should_hold_times_against_the_same_map_without_it() => (_tolls[0].TimedRuns, _tolls[0].TimePercent).ShouldEqual((6, (int?)150));
    [Fact] void should_not_compare_with_too_few_maps() => (_tolls[1].RunsWith, _tolls[1].Enough, _tolls[1].Difference).ShouldEqual((3, false, RateDifference.Unknown));
}
