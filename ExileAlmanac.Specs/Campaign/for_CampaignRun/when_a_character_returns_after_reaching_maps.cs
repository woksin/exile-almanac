using ExileAlmanac.Campaign.Listing;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Specs.Campaign.for_CampaignRun;

public class when_a_character_returns_after_reaching_maps : Specification
{
    static readonly DateTimeOffset _start = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    static readonly Area _first = new("G1_1", "First", 1, 1, AreaKind.Campaign);
    static readonly Area _second = new("G2_1", "Second", 2, 15, AreaKind.Campaign);
    static readonly Area _map = new("MapTest", "Test Map", 0, 65, AreaKind.Map);
    CampaignRun _run = null!;

    void Because() => _run = CampaignRun.Build(
        [Stay(_first, 0, 10), Stay(_second, 10, 25), Stay(_first, 25, 30), Stay(_map, 30, 40), Stay(_first, 40, 55)]).Single();

    static Visit Stay(Area area, int from, int to) => new(
        PlaySessionId.For(_start), area, area.Level, 1, _start.AddMinutes(from), _start.AddMinutes(to), "Wayfarer", false, 10, [], [], []);

    [Fact] void should_not_count_the_later_visit() => _run.Seconds.ShouldEqual(30 * 60);
    [Fact] void should_add_up_each_act() => _run.Acts.Select(act => act.Seconds).ShouldEqual([15 * 60, 15 * 60]);
    [Fact] void should_know_that_maps_were_reached() => _run.ReachedMaps.ShouldBeTrue();
}
