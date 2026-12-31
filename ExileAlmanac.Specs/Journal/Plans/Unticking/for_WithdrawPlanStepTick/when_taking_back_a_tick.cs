using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ExileAlmanac.Journal.Plans;
using ExileAlmanac.Journal.Plans.Closing;
using ExileAlmanac.Journal.Plans.Planning;
using ExileAlmanac.Journal.Plans.Ticking;
using ExileAlmanac.Journal.Plans.Unticking;

namespace ExileAlmanac.Specs.Journal.Plans.Unticking.for_WithdrawPlanStepTick;

public class when_taking_back_a_tick : Specification
{
    static readonly SessionPlanned _planned = new(60, [new(PlanStepKind.Own, 0, Guid.Empty, "Sort the stash")], Evening.Noon);
    static readonly PlanStepTicked _ticked = new(0, Evening.Noon);

    [Fact] Task should_accept_a_ticked_step() => Expect(true, _planned, _ticked);
    [Fact] Task should_refuse_a_step_without_a_tick() => Expect(false, _planned);
    [Fact] Task should_refuse_a_tick_taken_back_before() => Expect(false, _planned, _ticked, new PlanStepTickWithdrawn(0));
    [Fact] Task should_refuse_a_closed_plan() => Expect(false, _planned, _ticked, new SessionPlanClosed(Evening.Noon));

    static async Task Expect(bool accepted, params object[] events)
    {
        PlanId plan = Guid.NewGuid();
        using var scenario = new CommandScenario<WithdrawPlanStepTick>();
        scenario.Given.ForEventSource(plan).Events(events);
        var result = await scenario.Execute(new(plan, 0));
        result.IsSuccess.ShouldEqual(accepted);
    }
}
