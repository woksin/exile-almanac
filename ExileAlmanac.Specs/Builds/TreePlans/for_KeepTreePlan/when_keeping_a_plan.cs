using Cratis.Chronicle.Testing.EventSequences;
using Cratis.Monads;
using ExileAlmanac.Builds.TreePlans;
using ExileAlmanac.Builds.TreePlans.Keeping;
using ExileAlmanac.Journal.Characters;
using ExileAlmanac.Journal.Characters.Claiming;

namespace ExileAlmanac.Specs.Builds.TreePlans.for_KeepTreePlan;

public class when_keeping_a_plan : Specification
{
    readonly EventScenario _events = new();
    TreePlanKept _kept = null!;
    bool _stranger;

    async Task Establish() => await _events.Given.ForEventSource(new CharacterName("Wayfarer")).Events(new CharacterClaimed());

    async Task Because()
    {
        (await Keep("Wayfarer")).TryGetResult(out _kept);
        _stranger = (await Keep("Stranger")).IsSuccess;
    }

    void Destroy() => _events.Dispose();

    [Fact] void should_keep_the_name_without_the_space_around_it() => _kept.Name.ShouldEqual("Cold");
    [Fact] void should_keep_the_wanted_passives() => _kept.Wanted.ShouldContainOnly(3);
    [Fact] void should_keep_the_route() => _kept.Planned.ShouldContainOnly(new PlannedPassive(2, 0), new PlannedPassive(3, 30));
    [Fact] void should_refuse_a_character_that_is_not_claimed() => _stranger.ShouldBeFalse();
    [Fact] void should_refuse_a_plan_that_changes_nothing() => new KeepTreePlanValidator().Validate(Command("Wayfarer") with { Planned = [] }).IsValid.ShouldBeFalse();

    Task<Result<TreePlanKept, Cratis.Arc.Validation.ValidationResult>> Keep(string character) => Command(character).Handle(null, _events.ReadModels, TimeProvider.System);

    static KeepTreePlan Command(string character) => new(Guid.NewGuid(), character, " Cold ", "Witch", string.Empty, 72, [3], [new(2, 0), new(3, 30)], [], [new(1, 0)]);
}
