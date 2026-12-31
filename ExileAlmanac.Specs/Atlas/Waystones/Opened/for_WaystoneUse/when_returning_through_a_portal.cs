using ExileAlmanac.Atlas.Runs.Listing;
using ExileAlmanac.Atlas.Waystones.Opened;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Specs.Atlas.Waystones.Opened.for_WaystoneUse;

public class when_returning_through_a_portal : Specification
{
    static readonly DateTimeOffset _start = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    static readonly Area _map = new("MapTest", "Test Map", 0, 80, AreaKind.Map);
    WaystoneUse _use = null!;

    // The waystone is opened between two stays in the same instance, and the next instance comes after them.
    void Because() => _use = WaystoneUse.Match(
        [new(Guid.NewGuid(), "a", "Rare", 15, false, false, [], [], _start.AddMinutes(6), null, null)],
        MapRun.Build([Stay(7, 0, 5), Stay(7, 7, 9), Stay(8, 10, 15)], [], [], [])).Single();

    static Visit Stay(long instance, int from, int to) => new(
        PlaySessionId.For(_start), _map, 80, instance, _start.AddMinutes(from), _start.AddMinutes(to), "Wayfarer", false, 80, [], [], []);

    [Fact] void should_belong_to_the_next_new_map() => _use.RunId.ShouldEqual("MapTest:8");
}
