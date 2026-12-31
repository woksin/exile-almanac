using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using ExileAlmanac.Journal.Plans;
using ExileAlmanac.Journal.Plans.Closing;
using ExileAlmanac.Journal.Plans.Planning;

namespace ExileAlmanac.Specs.Journal.Plans.Closing.for_CloseSessionPlan;

public class when_it_was_closed_before : Specification
{
    readonly PlanId _plan = Guid.NewGuid();
    readonly CommandScenario<CloseSessionPlan> _scenario = new();
    CommandResult _result = null!;

    void Establish() => _scenario.Given.ForEventSource(_plan).Events(
        new SessionPlanned(60, [new(PlanStepKind.Own, 0, Guid.Empty, "Sort the stash")], Evening.Noon), new SessionPlanClosed(Evening.Noon.AddHours(1)));

    async Task Because() => _result = await _scenario.Execute(new(_plan));

    void Destroy() => _scenario.Dispose();

    [Fact] void should_refuse() => _result.IsSuccess.ShouldBeFalse();
    [Fact] Task should_record_nothing() => _scenario.ShouldNotHaveAppendedEvents();
}
