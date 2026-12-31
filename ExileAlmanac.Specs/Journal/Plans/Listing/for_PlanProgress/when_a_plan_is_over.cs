using ExileAlmanac.Journal.Plans.Listing;
using ExileAlmanac.Journal.Plans.Planning;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Specs.Journal.Plans.Listing.for_PlanProgress;

public class when_a_plan_is_over : Specification
{
    static readonly Visit[] _visits = [Evening.Map(1, 20, 25), Evening.Map(2, 70, 75), Evening.Map(3, 900, 905), Evening.Hideout(905, 906)];
    static readonly PlannedStep[] _steps = [new(PlanStepKind.Maps, 5, Guid.Empty, string.Empty)];

    static PlanProgress[] Follow(int now, params SessionPlan[] plans) => [.. PlanProgress.Follow(plans, _visits, Evening.Runs(_visits), [], Evening.Noon.AddMinutes(now))];
    static SessionPlan Plan(int at, int? closed = null) => new(Guid.NewGuid(), Evening.Noon.AddMinutes(at), 60, _steps, [], closed is null ? null : Evening.Noon.AddMinutes(closed.Value));

    [Fact] void should_stop_when_it_is_closed() => Follow(80, Plan(10, 60)).Select(plan => (plan.Current, plan.Steps[0].Done)).ShouldEqual([(false, 1)]);
    [Fact] void should_stop_when_the_next_one_is_made() => Follow(80, Plan(10), Plan(65)).Select(plan => (plan.Current, plan.Steps[0].Done)).ShouldEqual([(true, 1), (false, 1)]);
    [Fact] void should_not_collect_the_next_days_play() => Follow(910, Plan(10)).Select(plan => (plan.Current, plan.Steps[0].Done)).ShouldEqual([(false, 2)]);
}
