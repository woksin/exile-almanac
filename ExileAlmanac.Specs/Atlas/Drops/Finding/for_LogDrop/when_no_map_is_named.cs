using Cratis.Chronicle.Testing.EventSequences;
using ExileAlmanac.Atlas.Drops;
using ExileAlmanac.Atlas.Drops.Finding;
using ExileAlmanac.Atlas.Drops.Listing;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Journal.Sessions.Recording;

namespace ExileAlmanac.Specs.Atlas.Drops.Finding.for_LogDrop;

public class when_no_map_is_named : Specification
{
    static readonly DateTimeOffset _start = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    readonly EventScenario _played = new();
    readonly EventScenario _nothing = new();
    string _went = string.Empty;
    bool _again;
    bool _elsewhere;
    bool _neverInAMap;

    // The player opens one map, then another, and goes back into the first.
    void Establish() => _played.Given.ForEventSource(PlaySessionId.For(_start)).Events(
        new PlaySessionStarted(_start), Entered("MapOne", 1, 0), Entered("MapTwo", 2, 10), Entered("MapOne", 1, 20), new PlaySessionEnded(_start.AddMinutes(30)));

    async Task Because()
    {
        _went = (await Log().Handle(null, _played.ReadModels, TimeProvider.System)).GetResult().RunId;
        _again = (await Log().Handle(new Drop(Guid.NewGuid(), "League", FoundItem.Read("Orb")!, _went, _start), _played.ReadModels, TimeProvider.System)).IsSuccess;
        _elsewhere = (await Log("MapThree:3").Handle(null, _played.ReadModels, TimeProvider.System)).IsSuccess;
        _neverInAMap = (await Log().Handle(null, _nothing.ReadModels, TimeProvider.System)).IsSuccess;
    }

    void Destroy()
    {
        _played.Dispose();
        _nothing.Dispose();
    }

    [Fact] void should_give_it_to_the_map_the_player_was_in_last() => _went.ShouldEqual("MapOne:1");
    [Fact] void should_refuse_the_same_drop_twice() => _again.ShouldBeFalse();
    [Fact] void should_refuse_a_map_that_was_never_played() => _elsewhere.ShouldBeFalse();
    [Fact] void should_refuse_when_no_map_was_played() => _neverInAMap.ShouldBeFalse();

    static LogDrop Log(string run = "") => new(Guid.NewGuid(), "League", "Orb", run);

    static AreaEntered Entered(string area, long instance, int minute) => new(area, 80, instance, _start.AddMinutes(minute));
}
