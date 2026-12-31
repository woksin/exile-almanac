using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using ExileAlmanac.Gear;
using ExileAlmanac.Gear.Correcting;
using ExileAlmanac.Gear.Discarding;
using ExileAlmanac.Gear.Keeping;

namespace ExileAlmanac.Specs.Gear.Correcting.for_CorrectItemOrigin;

public class when_it_was_removed_from_the_notebook : Specification
{
    readonly NotebookItemId _item = Guid.NewGuid();
    readonly CommandScenario<CorrectItemOrigin> _scenario = new();
    CommandResult _result = null!;

    void Establish() => _scenario.Given.ForEventSource(_item).Events(
        new ItemKept(Items.Text("Rings", "Thing"), ItemOrigin.Dropped, 0, "League", string.Empty, string.Empty, Items.Start), new KeptItemDiscarded(Items.Start.AddDays(1)));

    async Task Because() => _result = await _scenario.Execute(new(_item, ItemOrigin.Bought, 2, string.Empty));

    void Destroy() => _scenario.Dispose();

    [Fact] void should_refuse_it() => _result.IsSuccess.ShouldBeFalse();
    [Fact] Task should_record_nothing() => _scenario.ShouldNotHaveAppendedEvents();
}
