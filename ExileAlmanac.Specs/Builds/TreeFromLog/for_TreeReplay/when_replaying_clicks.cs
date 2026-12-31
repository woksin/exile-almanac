using ExileAlmanac.Builds;
using ExileAlmanac.Builds.Listing;
using ExileAlmanac.Builds.TreeFromLog;
using ExileAlmanac.Demo.Filling;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Journal.Sessions.PassiveClicks;

namespace ExileAlmanac.Specs.Builds.TreeFromLog.for_TreeReplay;

public class when_replaying_clicks : Specification
{
    static readonly DateTimeOffset _start = new(2026, 1, 2, 19, 0, 0, TimeSpan.Zero);
    static readonly PlaySessionId _session = PlaySessionId.For(_start);
    static readonly int[] _route = InventedBuild.Route;

    [Fact]
    void should_take_the_later_of_two_picks()
    {
        var tree = Replay([], Pick(1, _route[0]), Pick(2, _route[1]), Pick(70, _route[1]));
        tree.Order.Select(click => (click.Passive, click.Level)).ShouldContainOnly((_route[0], 11), (_route[1], 12));
        tree.Doubts.Single().Kind.ShouldEqual(DoubtKind.PickedAgain);
        tree.Doubts.Single().Click.At.ShouldEqual(_start.AddSeconds(2));
    }

    [Fact]
    void should_drop_what_was_taken_back() =>
        Replay([], Pick(1, _route[0]), Pick(2, _route[1]), Pick(3, _route[1]) with { TakenBack = true }).Steps[^1].Passives.Select(passive => passive.Id).ShouldContainOnly(_route[0]);

    [Fact]
    void should_leave_out_and_count_ids_that_are_not_on_the_tree()
    {
        var tree = Replay([], Pick(1, _route[0]), new(false, _start.AddSeconds(2), "atlas_or_unknown_9", "Somewhere Else"));
        tree.OffTree.ShouldEqual(1);
        tree.Steps[^1].Passives.Select(passive => passive.Id).ShouldContainOnly(_route[0]);
    }

    [Fact]
    void should_leave_out_a_pick_that_does_not_connect()
    {
        var tree = Replay([], Pick(1, _route[0]), Pick(2, _route[30]));
        tree.Steps[^1].Passives.Select(passive => passive.Id).ShouldContainOnly(_route[0]);
        tree.Doubts.Single().Kind.ShouldEqual(DoubtKind.NotJoined);
    }

    [Fact]
    void should_go_on_from_a_saved_version()
    {
        var sheet = new BuildSheet(11, InventedBuild.Class, InventedBuild.Ascendancy, "", [], [], 0, "1_0", [new(_route[0], 0), new(_route[1], 1)], "", []);
        var tree = Replay([new(Guid.NewGuid(), "Trailkeeper", sheet, "", "", _start.AddSeconds(10), _start.AddDays(1))], Pick(1, _route[0]), Pick(2, InventedBuild.GivenUp[0]), Pick(20, _route[2]));
        tree.Steps[^1].Passives.Select(passive => passive.Id).ShouldContainOnly(_route[..3]);
        tree.Doubts.Single().Kind.ShouldEqual(DoubtKind.NotInVersion);
        tree.PickedSince.ShouldContainOnly(_route[2]);
        tree.GoneSince.ShouldBeEmpty();
    }

    static PassiveClick Pick(int second, int number) => new(false, _start.AddSeconds(second), ExileAlmanac.Builds.Playing.PlannerCatalog.Passive(number)!, "");

    static LoggedTree Replay(BuildVersion[] versions, params PassiveClick[] clicks) => TreeReplay.Of(
        "Trailkeeper",
        [new(_session, AreaCatalog.Find("G1_11"), 10, 7, _start, _start.AddHours(1), "Trailkeeper", false, 12, [], [new(12, "Stormweaver", _start.AddMinutes(1))], [])],
        [new(_session, clicks)], versions);
}
