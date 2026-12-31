using ExileAlmanac.Journal.Plans.Planning;

namespace ExileAlmanac.Specs.Journal.Plans.Planning.for_PlanSession;

public class when_a_step_makes_no_sense : Specification
{
    static readonly PlannedStep _maps = new(PlanStepKind.Maps, 5, Guid.Empty, string.Empty);

    static bool Accepts(int minutes, params PlannedStep[] steps) => new PlanSessionValidator().Validate(new PlanSession(Guid.NewGuid(), minutes, steps)).IsValid;

    [Fact] void should_accept_a_plain_plan() => Accepts(60, _maps, new(PlanStepKind.Area, 0, Guid.Empty, "The Well of Souls")).ShouldBeTrue();
    [Fact] void should_refuse_a_plan_without_steps() => Accepts(60).ShouldBeFalse();
    [Fact] void should_refuse_a_plan_without_time() => Accepts(0, _maps).ShouldBeFalse();
    [Fact] void should_refuse_the_same_kind_of_maps_twice() => Accepts(60, _maps, _maps with { Number = 2 }).ShouldBeFalse();
    [Fact] void should_refuse_an_area_nobody_knows() => Accepts(60, new PlannedStep(PlanStepKind.Area, 0, Guid.Empty, "Nowhere")).ShouldBeFalse();
    [Fact] void should_refuse_a_level_above_the_last() => Accepts(60, new PlannedStep(PlanStepKind.Level, 101, Guid.Empty, string.Empty)).ShouldBeFalse();
}
