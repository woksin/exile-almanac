using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using ExileAlmanac.Journal.Markers;
using ExileAlmanac.Journal.Markers.Marking;
using ExileAlmanac.Journal.Markers.Withdrawing;

namespace ExileAlmanac.Specs.Journal.Markers.Withdrawing.for_WithdrawDayMark;

public class when_it_was_already_withdrawn : Specification
{
    readonly MarkId _mark = Guid.NewGuid();
    readonly CommandScenario<WithdrawDayMark> _scenario = new();
    CommandResult _result = null!;

    void Establish() => _scenario.Given.ForEventSource(_mark).Events(new DayMarked("2025-06-20", "Patch 1.0.2"), new DayMarkWithdrawn());

    async Task Because() => _result = await _scenario.Execute(new(_mark));

    void Destroy() => _scenario.Dispose();

    [Fact] void should_refuse_it() => _result.IsSuccess.ShouldBeFalse();
    [Fact] Task should_record_nothing() => _scenario.ShouldNotHaveAppendedEvents();
}
