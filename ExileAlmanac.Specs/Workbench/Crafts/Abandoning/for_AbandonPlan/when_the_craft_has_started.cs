using ExileAlmanac.Workbench.Crafts;
using ExileAlmanac.Workbench.Crafts.Abandoning;
using ExileAlmanac.Workbench.Crafts.Listing;
using ExileAlmanac.Workbench.Crafts.Plans;

namespace ExileAlmanac.Specs.Workbench.Crafts.Abandoning.for_AbandonPlan;

public class when_the_craft_has_started : Specification
{
    static readonly DateTimeOffset _at = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    static readonly CraftId _craft = Guid.NewGuid();
    static readonly CraftPlan _plan = new(_craft, "League", "A ring", 1, 0, [], _at);
    static readonly Craft _started = new(_craft, "League", "A ring", null, 1, CraftState.Underway, [], 1, 0, string.Empty, _at, null);

    [Fact] void should_refuse_it() => new AbandonPlan(_craft).Handle(_plan, _started).IsSuccess.ShouldBeFalse();
    [Fact] void should_allow_it_before() => new AbandonPlan(_craft).Handle(_plan, null).IsSuccess.ShouldBeTrue();
}
