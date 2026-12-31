using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using ExileAlmanac.Gear;
using ExileAlmanac.Gear.Discarding;
using ExileAlmanac.Gear.Keeping;
using ExileAlmanac.Gear.PuttingOn;

namespace ExileAlmanac.Specs.Gear.Discarding.for_DiscardItem;

public class when_it_has_been_worn : Specification
{
    readonly NotebookItemId _item = Guid.NewGuid();
    readonly CommandScenario<DiscardItem> _scenario = new();
    CommandResult _result = null!;

    void Establish() => _scenario.Given.ForEventSource(_item).Events(
        new ItemKept(Items.Text("Rings", "Thing"), ItemOrigin.Dropped, 0, "League", string.Empty, string.Empty, Items.Start), new ItemPutOn("Mira", GearSlot.LeftRing, Items.Start));

    async Task Because() => _result = await _scenario.Execute(new(_item));

    void Destroy() => _scenario.Dispose();

    [Fact] void should_refuse_it() => _result.IsSuccess.ShouldBeFalse();
    [Fact] Task should_record_nothing() => _scenario.ShouldNotHaveAppendedEvents();
}
