using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using ExileAlmanac.Gear;
using ExileAlmanac.Gear.Keeping;
using ExileAlmanac.Gear.PuttingOn;

namespace ExileAlmanac.Specs.Gear.PuttingOn.for_PutOnItem;

public class when_its_class_has_no_known_slot : Specification
{
    readonly NotebookItemId _item = Guid.NewGuid();
    readonly CommandScenario<PutOnItem> _scenario = new();
    CommandResult _result = null!;

    void Establish() => _scenario.Given.ForEventSource(_item).Events(
        new ItemKept(Items.Text("A Class From The Future", "Thing"), ItemOrigin.Dropped, 0, "League", string.Empty, string.Empty, Items.Start));

    async Task Because() => _result = await _scenario.Execute(new(_item, "Mira", GearSlot.MainHand, null));

    void Destroy() => _scenario.Dispose();

    [Fact] void should_refuse_it() => _result.IsSuccess.ShouldBeFalse();
    [Fact] Task should_record_nothing() => _scenario.ShouldNotHaveAppendedEvents();
}
