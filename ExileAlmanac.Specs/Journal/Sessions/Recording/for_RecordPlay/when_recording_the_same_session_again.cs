using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Journal.Sessions.Recording;

namespace ExileAlmanac.Specs.Journal.Sessions.Recording.for_RecordPlay;

public class when_recording_the_same_session_again : Specification
{
    static readonly DateTimeOffset _start = new(2026, 12, 11, 20, 0, 0, TimeSpan.Zero);
    readonly CommandScenario<RecordPlay> _scenario = new();
    CommandResult _result = null!;

    void Establish() => _scenario.Given.ForEventSource(PlaySessionId.For(_start)).Events(
        new PlaySessionStarted(_start), new AreaEntered("G1_1", 1, 42, _start), new PlaySessionEnded(_start.AddMinutes(9)));

    async Task Because() => _result = await _scenario.Execute(new(
        PlaySessionId.For(_start), _start, [new(PlayEntryKind.Area, _start, "G1_1", Number: 1, Instance: 42)], _start.AddMinutes(9)));

    void Destroy() => _scenario.Dispose();

    [Fact] void should_accept_it() => _result.ShouldBeSuccessful();
    [Fact] Task should_record_nothing_new() => _scenario.ShouldNotHaveAppendedEvents();
}
