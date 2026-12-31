using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using ExileAlmanac.Gear;
using ExileAlmanac.Gear.Keeping;
using ExileAlmanac.Gear.PuttingOn;
using ExileAlmanac.Gear.TakingOff;

namespace ExileAlmanac.Specs.Gear.TakingOff.for_TakeOffItem;

public class when_it_was_taken_off_already : Specification
{
    readonly NotebookItemId _item = Guid.NewGuid();
    readonly CommandScenario<TakeOffItem> _scenario = new();
    CommandResult _result = null!;

    void Establish() => _scenario.Given.ForEventSource(_item).Events(
        new ItemKept(Items.Text("Rings", "Thing"), ItemOrigin.Dropped, 0, "League", string.Empty, string.Empty, Items.Start), new ItemPutOn("Mira", GearSlot.LeftRing, Items.Start), new ItemTakenOff(Items.Start.AddDays(1)));

    async Task Because() => _result = await _scenario.Execute(new(_item));

    void Destroy() => _scenario.Dispose();

    [Fact] void should_refuse_it() => _result.IsSuccess.ShouldBeFalse();
    [Fact] Task should_record_nothing() => _scenario.ShouldNotHaveAppendedEvents();
}
