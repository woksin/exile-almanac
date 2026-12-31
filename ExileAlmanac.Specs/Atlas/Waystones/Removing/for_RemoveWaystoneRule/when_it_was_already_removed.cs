using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using ExileAlmanac.Atlas.Waystones;
using ExileAlmanac.Atlas.Waystones.Adding;
using ExileAlmanac.Atlas.Waystones.Removing;

namespace ExileAlmanac.Specs.Atlas.Waystones.Removing.for_RemoveWaystoneRule;

public class when_it_was_already_removed : Specification
{
    readonly WaystoneRuleId _rule = Guid.NewGuid();
    readonly CommandScenario<RemoveWaystoneRule> _scenario = new();
    CommandResult _result = null!;

    void Establish() => _scenario.Given.ForEventSource(_rule).Events(
        new WaystoneRuleAdded(WaystoneWish.Avoid, "Monster Life", null, null, string.Empty, DateTimeOffset.UnixEpoch), new WaystoneRuleRemoved());

    async Task Because() => _result = await _scenario.Execute(new(_rule));

    void Destroy() => _scenario.Dispose();

    [Fact] void should_refuse_it() => _result.IsSuccess.ShouldBeFalse();
    [Fact] Task should_record_nothing() => _scenario.ShouldNotHaveAppendedEvents();
}
