using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ExileAlmanac.Atlas.Waystones;
using ExileAlmanac.Atlas.Waystones.Adding;

namespace ExileAlmanac.Specs.Atlas.Waystones.Adding.for_AddWaystoneRule;

public class when_the_text_is_a_whole_copied_line : Specification
{
    readonly WaystoneRuleId _rule = Guid.NewGuid();
    readonly CommandScenario<AddWaystoneRule> _scenario = new();

    async Task Because() => await _scenario.Execute(new(_rule, WaystoneWish.LookFor, "25(20-25)% more Monster Life", 20, null, " more to kill "));

    void Destroy() => _scenario.Dispose();

    [Fact] Task should_keep_the_words_and_leave_the_number_open() =>
        _scenario.ShouldHaveAppendedEvent<AddWaystoneRule, WaystoneRuleAdded>(
        _rule, added => (added.Text, added.Min, added.Reason) == ("#% more Monster Life", 20, "more to kill"));
}
