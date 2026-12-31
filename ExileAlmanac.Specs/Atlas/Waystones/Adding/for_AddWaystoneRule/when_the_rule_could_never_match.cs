using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using ExileAlmanac.Atlas.Waystones;
using ExileAlmanac.Atlas.Waystones.Adding;

namespace ExileAlmanac.Specs.Atlas.Waystones.Adding.for_AddWaystoneRule;

public class when_the_rule_could_never_match : Specification
{
    readonly CommandScenario<AddWaystoneRule> _scenario = new();
    CommandResult _withoutWords = null!;
    CommandResult _withOnlyANumber = null!;
    CommandResult _withTheRangeTurnedAround = null!;

    async Task Because()
    {
        _withoutWords = await _scenario.Execute(Rule(" "));
        _withOnlyANumber = await _scenario.Execute(Rule("25(20-25)%"));
        _withTheRangeTurnedAround = await _scenario.Execute(Rule("Monster Life", 30, 20));
    }

    void Destroy() => _scenario.Dispose();

    static AddWaystoneRule Rule(string text, double? min = null, double? max = null) => new(Guid.NewGuid(), WaystoneWish.Avoid, text, min, max, string.Empty);

    [Fact] void should_refuse_one_without_words() => _withoutWords.IsSuccess.ShouldBeFalse();
    [Fact] void should_refuse_one_with_only_a_number() => _withOnlyANumber.IsSuccess.ShouldBeFalse();
    [Fact] void should_refuse_a_range_turned_around() => _withTheRangeTurnedAround.IsSuccess.ShouldBeFalse();
    [Fact] Task should_record_nothing() => _scenario.ShouldNotHaveAppendedEvents();
}
