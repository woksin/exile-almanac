using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using ExileAlmanac.Atlas.Waystones;
using ExileAlmanac.Atlas.Waystones.Opening;

namespace ExileAlmanac.Specs.Atlas.Waystones.Opening.for_OpenWaystone;

public class when_it_is_already_written_down : Specification
{
    readonly OpenedWaystoneId _waystone = Guid.NewGuid();
    readonly CommandScenario<OpenWaystone> _scenario = new();
    CommandResult _result = null!;

    void Establish() => _scenario.Given.ForEventSource(_waystone).Events(
        new WaystoneOpened("Waystone", "Rare", 15, false, false, [], ["25% more Monster Life"], DateTimeOffset.UnixEpoch));

    async Task Because() => _result = await _scenario.Execute(new(_waystone, "Waystone", "Rare", 15, false, false, [], ["25% more Monster Life"], DateTimeOffset.UnixEpoch));

    void Destroy() => _scenario.Dispose();

    [Fact] void should_refuse_it() => _result.IsSuccess.ShouldBeFalse();
    [Fact] Task should_record_nothing() => _scenario.ShouldNotHaveAppendedEvents();
}
