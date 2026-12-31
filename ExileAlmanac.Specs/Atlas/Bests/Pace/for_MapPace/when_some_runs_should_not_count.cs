using ExileAlmanac.Atlas.Bests;
using ExileAlmanac.Atlas.Bests.Pace;
using ExileAlmanac.Atlas.Runs.Listing;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Specs.Atlas.Bests.Pace.for_MapPace;

public class when_some_runs_should_not_count : Specification
{
    static readonly DateTimeOffset _start = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    static readonly Area _map = new("MapTest", "Test Map", 0, 80, AreaKind.Map);
    MapRun[] _runs = null!;
    MapPace _pace = null!;

    void Because()
    {
        _runs =
        [
            .. MapRun.Build(
                [Run(1, 600), Run(2, 20), Run(3, 90, 1), Run(4, 100), Run(5, 400, 1), Run(6, 500), Run(7, 480), Run(8, 460), Run(9, 420), Run(10, 61)],
                [], [], [new("MapTest:4", false), new("MapTest:5", true), new("MapTest:10", true)]).OrderBy(run => run.StartedAt)
        ];
        _pace = MapPace.Build(_runs).Single();
    }

    static Visit Run(int number, int seconds, int deaths = 0) => new(
        PlaySessionId.For(_start), _map, 80, number, _start.AddHours(number), _start.AddHours(number).AddSeconds(seconds), "Wayfarer", false, 80,
        [.. Enumerable.Repeat(_start.AddHours(number), deaths)], [], []);

    [Fact] void should_say_why_each_does_or_does_not() => _runs.Select(run => run.Standing).ShouldEqual(
        [
            TimeStanding.Counts, TimeStanding.LeftAtOnce, TimeStanding.Died, TimeStanding.LeftOutByPlayer, TimeStanding.CountedByPlayer,
            TimeStanding.Counts, TimeStanding.Counts, TimeStanding.Counts, TimeStanding.Counts, TimeStanding.Unfinished
        ]);
    [Fact] void should_only_time_those_that_do() => (_pace.Runs, _pace.Counted, _pace.FastestSeconds, _pace.MedianSeconds, _pace.LatestSeconds).ShouldEqual((10, 6, 400, 470, 420));
    [Fact] void should_compare_the_last_three_with_those_before() => _pace.TrendSeconds.ShouldEqual(460 - 500);
}
