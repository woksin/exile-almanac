using ExileAlmanac.Builds.TreeFromLog;
using ExileAlmanac.Demo.Filling;
using ExileAlmanac.Journal.LogFile.Reading;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Journal.Sessions.Listing;
using ExileAlmanac.Journal.Sessions.PassiveClicks;

namespace ExileAlmanac.Specs.Demo.Filling.for_InventedLog;

public class when_replaying_the_invented_clicks : Specification
{
    LoggedTree _first = null!;
    LoggedTree _second = null!;
    int _final;

    void Because()
    {
        var reader = new LogReader(TimeZoneInfo.Utc);
        foreach (var line in InventedLog.Write(new(2026, 6, 12, 20, 20, 0)))
            reader.Read(line);
        var visits = Timeline.Build(
            reader.Sessions.Select(session => new PlaySession(PlaySessionId.For(session.StartedAt), session.StartedAt, session.LastSeenAt, [.. session.Entries])),
            [new(InventedLog.First, false), new(InventedLog.Second, false)]);
        SessionPassiveClicks[] clicks = [.. reader.Sessions.Select(session => new SessionPassiveClicks(PlaySessionId.For(session.StartedAt), [.. session.PassiveClicks]))];
        _first = TreeReplay.Of(InventedLog.First, visits, clicks, []);
        _second = TreeReplay.Of(InventedLog.Second, visits, clicks, []);
        _final = reader.Names.Single(name => name.Name == InventedLog.Second).Level;
    }

    [Fact] void should_end_at_the_saved_build() => _second.Steps[^1].Passives.Select(passive => passive.Id).Order()
        .ShouldEqual(InventedBuild.Passives(InventedBuild.Versions, _final).Concat(InventedBuild.Ascended(InventedBuild.Versions)).Order());
    [Fact] void should_have_one_cancelled_plan() => _second.Doubts.Select(doubt => doubt.Kind).ShouldContainOnly(DoubtKind.PickedAgain);
    [Fact] void should_give_the_first_character_a_tree_that_connects() => (_first.Clicks > 20 && _first.Doubts.Length == 0 && _first.Class == "Warrior").ShouldBeTrue();
}
