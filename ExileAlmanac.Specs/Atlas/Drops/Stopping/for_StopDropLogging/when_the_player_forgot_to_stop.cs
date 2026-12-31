using Cratis.Chronicle.Testing.EventSequences;
using ExileAlmanac.Atlas.Drops.Stopping;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Journal.Sessions.Recording;
using ExileAlmanac.Specs.Atlas.Drops.for_DropBook;

namespace ExileAlmanac.Specs.Atlas.Drops.Stopping.for_StopDropLogging;

public class when_the_player_forgot_to_stop : Specification
{
    readonly EventScenario _played = new();
    DateTimeOffset _stoppedAt;
    bool _beforeItStarted;
    bool _whenOff;

    void Establish() => _played.Given.ForEventSource(PlaySessionId.For(TestMaps.Start)).Events(
        new PlaySessionStarted(TestMaps.Start), Entered("MapOne", 0), Entered("MapTwo", 1), Entered("MapThree", 2), new PlaySessionEnded(TestMaps.At(3)));

    async Task Because()
    {
        _stoppedAt = (await new StopDropLogging("MapTwo:1").Handle(TestMaps.Log(1), _played.ReadModels, TimeProvider.System)).GetResult().StoppedAt;
        _beforeItStarted = (await new StopDropLogging("MapOne:9").Handle(TestMaps.Log(1.5), _played.ReadModels, TimeProvider.System)).IsSuccess;
        _whenOff = (await new StopDropLogging(string.Empty).Handle(TestMaps.Log(0, 1), _played.ReadModels, TimeProvider.System)).IsSuccess;
    }

    void Destroy() => _played.Dispose();

    [Fact] void should_stop_as_of_the_end_of_that_map() => _stoppedAt.ShouldEqual(TestMaps.At(2));
    [Fact] void should_refuse_a_map_from_before_logging_started() => _beforeItStarted.ShouldBeFalse();
    [Fact] void should_refuse_when_not_logging() => _whenOff.ShouldBeFalse();

    static AreaEntered Entered(string area, int hour) => new(area, 80, hour == 0 ? 9 : hour, TestMaps.At(hour));
}
