using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ExileAlmanac.Journal.Plans;
using ExileAlmanac.Journal.Plans.Closing;
using ExileAlmanac.Journal.Plans.Planning;
using ExileAlmanac.Journal.Plans.Ticking;

namespace ExileAlmanac.Specs.Journal.Plans.Ticking.for_TickPlanStep;

public class when_there_is_nothing_to_tick : Specification
{
    static readonly SessionPlanned _planned = new(60, [new(PlanStepKind.Own, 0, Guid.Empty, "Sort the stash")], Evening.Noon);

    [Fact] Task should_refuse_a_closed_plan() => Refuses(0, _planned, new SessionPlanClosed(Evening.Noon));
    [Fact] Task should_refuse_a_step_the_plan_does_not_have() => Refuses(1, _planned);
    [Fact] Task should_refuse_a_step_that_is_ticked_off() => Refuses(0, _planned, new PlanStepTicked(0, Evening.Noon));

    static async Task Refuses(int step, params object[] events)
    {
        PlanId plan = Guid.NewGuid();
        using var scenario = new CommandScenario<TickPlanStep>();
        scenario.Given.ForEventSource(plan).Events(events);
        var result = await scenario.Execute(new(plan, step));
        result.IsSuccess.ShouldBeFalse();
        result.ValidationResults.ShouldNotBeEmpty();
        await scenario.ShouldNotHaveAppendedEvents();
    }
}
