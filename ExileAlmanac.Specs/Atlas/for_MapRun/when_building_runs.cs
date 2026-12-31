using ExileAlmanac.Atlas.Runs.Listing;
using ExileAlmanac.Atlas.Strategies.Listing;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Specs.Atlas.for_MapRun;

public class when_building_runs : Specification
{
    static readonly DateTimeOffset _start = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    static readonly Strategy _breach = new(Guid.NewGuid(), "Breach", string.Empty, _start.AddMinutes(20), _start.AddMinutes(40));
    static readonly Area _map = new("MapTest", "Test Map", 0, 80, AreaKind.Map);
    static readonly Area _hideout = new("HideoutTest", "Test Hideout", 0, 1, AreaKind.Hideout);
    MapRun[] _runs = null!;

    void Because() => _runs =
    [
        .. MapRun.Build(
            [Stay(_map, 7, 0, 5), Stay(_hideout, 1, 5, 6), Stay(_map, 7, 6, 10, deaths: 1), Stay(_map, 8, 25, 30), Stay(_map, 9, 45, 50)],
            [new("MapTest:8", 1.5, "lucky")],
            [_breach],
            []).OrderBy(run => run.StartedAt)
    ];

    static Visit Stay(Area area, long instance, int from, int to, int deaths = 0) => new(
        PlaySessionId.For(_start), area, area.Level, instance, _start.AddMinutes(from), _start.AddMinutes(to), "Wayfarer", false, 80,
        [.. Enumerable.Range(0, deaths).Select(_ => _start.AddMinutes(from))], [], []);

    [Fact] void should_join_portals_into_the_same_map() => (_runs.Length, _runs[0].Entries, _runs[0].Deaths).ShouldEqual((3, 2, 1));
    [Fact] void should_only_count_time_inside() => _runs[0].Seconds.ShouldEqual(9 * 60);
    [Fact] void should_count_a_run_towards_the_strategy_that_was_running() => _runs.Select(run => run.Strategy).ShouldEqual([string.Empty, "Breach", string.Empty]);
    [Fact] void should_carry_the_noted_yield() => (_runs[1].HasYield, _runs[1].YieldDivine).ShouldEqual((true, 1.5));
}
