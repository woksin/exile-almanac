using ExileAlmanac.Atlas.Bests;
using ExileAlmanac.Atlas.Runs.Listing;
using ExileAlmanac.Atlas.Waystones.Opened;

namespace ExileAlmanac.Specs.Atlas.Waystones.Opened.for_WaystoneUse;

public class when_matching_waystones_to_maps : Specification
{
    static readonly DateTimeOffset _start = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

    static MapRun Run(string id, int from) => new(
        id, id, id, 80, "Wayfarer", _start.AddMinutes(from), _start.AddMinutes(from + 5), 300, 1, 0, 0, Guid.Empty, string.Empty, false, 0, string.Empty, TimeStanding.Counts);

    static OpenedWaystone Stone(string name, int at, string? picked = null, int pickedAt = 0) => new(
        Guid.NewGuid(), name, "Rare", 15, false, false, [], [], _start.AddMinutes(at), picked, picked is null ? null : _start.AddMinutes(pickedAt));

    static string Fates(OpenedWaystone[] stones, params MapRun[] runs) =>
        string.Join(", ", WaystoneUse.Match(stones, runs).OrderBy(use => use.Name).Select(use => $"{use.Name} {use.Fate} {use.RunId}".Trim()));

    [Fact] void should_take_the_next_map() => Fates([Stone("a", 10)], Run("old", 5), Run("next", 12), Run("later", 20)).ShouldEqual("a Matched next");
    [Fact] void should_still_take_a_map_at_the_end_of_the_window() => Fates([Stone("a", 0)], Run("next", 15)).ShouldEqual("a Matched next");
    [Fact] void should_not_take_a_map_that_starts_too_late() => Fates([Stone("a", 0)], Run("next", 16)).ShouldEqual("a NoMap");
    [Fact] void should_wait_while_no_map_has_followed() => Fates([Stone("a", 10)], Run("old", 5)).ShouldEqual("a Waiting");
    [Fact] void should_count_only_the_last_of_two_before_one_map() => Fates([Stone("a", 0), Stone("b", 2)], Run("next", 4), Run("later", 8)).ShouldEqual("a NotUsed, b Matched next");
    [Fact] void should_give_each_map_its_own() => Fates([Stone("a", 0), Stone("b", 6)], Run("one", 1), Run("two", 7)).ShouldEqual("a Matched one, b Matched two");
    [Fact] void should_let_the_pick_of_the_player_win() => Fates([Stone("a", 0), Stone("b", 30, "one", 40)], Run("one", 1), Run("two", 7)).ShouldEqual("a NotUsed, b Matched one");
    [Fact] void should_let_the_latest_pick_win() => Fates([Stone("a", 0, "one", 50), Stone("b", 30, "one", 40)], Run("one", 1)).ShouldEqual("a Matched one, b NotUsed");
}
