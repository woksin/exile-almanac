using ExileAlmanac.Atlas.Drops;
using ExileAlmanac.Atlas.Drops.Maps;

namespace ExileAlmanac.Specs.Atlas.Drops.for_DropBook;

public class when_only_some_maps_were_logged : Specification
{
    DropBook _stopped = null!;
    DropBook _going = null!;

    void Because()
    {
        _stopped = DropBook.Build([.. Enumerable.Range(1, 6).Select(map => TestMaps.Visit(map))], [], [TestMaps.Log(2.1, 5.1)], [new("MapTest:4", true)], [], []);
        _going = DropBook.Build([TestMaps.Visit(1), TestMaps.Visit(2)], [], [TestMaps.Log(0.5)], [], [], []);
    }

    [Fact] void should_only_count_whole_maps_in_between() => StandingsOf(_stopped).ShouldEqual(
        [DropRunStanding.NotLogged, DropRunStanding.NotLogged, DropRunStanding.Counts, DropRunStanding.LeftOut, DropRunStanding.NotLogged, DropRunStanding.NotLogged]);
    [Fact] void should_wait_for_the_map_the_player_is_still_in() => StandingsOf(_going).ShouldEqual([DropRunStanding.Counts, DropRunStanding.Underway]);

    static DropRunStanding[] StandingsOf(DropBook book) => [.. book.Runs.OrderBy(run => run.StartedAt).Select(run => run.Standing)];
}
