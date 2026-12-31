using ExileAlmanac.Specs.Recap;
using ExileAlmanac.Today.SinceLastHere;

namespace ExileAlmanac.Specs.Today.SinceLastHere.for_Briefing;

public class when_maps_were_run_since_last_here : Specification
{
    BriefingLine[] _lines = [];

    void Because() => _lines = Briefing.Write(
        new(
            [
                Play.Stay(Play.Map, Play.Noon(1), 10),
                Play.Stay(Play.OtherMap, Play.Noon(1).AddHours(1), 10),
                Play.Stay(Play.Map, Play.Noon(3), 8),
                Play.Stay(Play.OtherMap, Play.Noon(3).AddHours(1), 5, deaths: [1]),
                Play.Stay(Play.Town, Play.Noon(3).AddHours(2), 2),
            ],
            [], [], [], [], [], [], []),
        Play.Noon(2), "League", Play.Noon(4));

    [Fact] void should_name_only_the_time_that_counts_as_fastest() =>
        _lines.Where(line => line.Kind == BriefingKind.FastestTime).Select(line => (line.Name, line.Seconds, line.Before)).ShouldEqual([("Test Map", 480, 600d)]);
    [Fact] void should_put_the_fastest_time_before_the_play() => _lines.Select(line => line.Kind).ShouldEqual([BriefingKind.FastestTime, BriefingKind.Played]);
    [Fact] void should_count_only_the_play_since_then() => (_lines[^1].Seconds, _lines[^1].Maps, _lines[^1].Deaths).ShouldEqual((900, 2, 1));
}
