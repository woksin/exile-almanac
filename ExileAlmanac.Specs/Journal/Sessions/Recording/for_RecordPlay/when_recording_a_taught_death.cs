using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using ExileAlmanac.Journal.LogFile.RecognisingDeaths;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Journal.Sessions.Recording;

namespace ExileAlmanac.Specs.Journal.Sessions.Recording.for_RecordPlay;

public class when_recording_a_taught_death : Specification
{
    static readonly DateTimeOffset _start = new(2026, 1, 2, 19, 0, 0, TimeSpan.Zero);
    static readonly PlaySessionId _session = PlaySessionId.For(_start);
    readonly Guid _line = Guid.NewGuid();
    readonly PlayEntry _death = new(PlayEntryKind.Death, _start.AddMinutes(3), "Trailkeeper");

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    async Task should_only_append_new_deaths_with_the_choice_that_produced_them(bool recorded)
    {
        using var scenario = new CommandScenario<RecordPlay>();
        scenario.Given.ForEventSource(_session).Events(new PlaySessionStarted(_start), new AreaEntered("G1_11", 10, 1, _start));
        if (recorded)
            scenario.Given.ForEventSource(_session).Events(new DeathsReadFromRecognisedLine(_line, [_death]));

        CommandResult result = await scenario.Execute(new(_session, _start, []) { DeathLineId = _line, RecognisedDeaths = [_death] });

        result.ShouldBeSuccessful();
        if (recorded)
            await scenario.ShouldNotHaveAppendedEvents();
        else
            await scenario.ShouldHaveAppendedEventsInOrder(new DeathsReadFromRecognisedLine(_line, [_death]));
    }
}
