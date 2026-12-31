using ExileAlmanac.Workbench.Crafts.Costs;

namespace ExileAlmanac.Specs.Workbench.Crafts.Costs.for_CraftCost;

// The expected figures come from adding up every outcome of the two open steps by hand: average 10, half within 8, nine in ten within 19.
public class when_steps_are_tried_until_they_work : Specification
{
    CraftCost _cost = null!;
    CraftCost _certain = null!;

    void Because()
    {
        _cost = CraftCost.CostOfSteps(10, 23.4, 14, [1, 2, 5], [50, 25, 100]);
        _certain = CraftCost.CostOfSteps(10, 15, 14, [5], [100]);
    }

    [Fact] void should_know_the_average() => _cost.ExpectedDivine.ShouldBeInRange(24.999, 25.001);
    [Fact] void should_know_what_half_stay_within() => _cost.HalfDivine.ShouldBeInRange(22.9, 23.1);
    [Fact] void should_know_what_nine_in_ten_stay_within() => _cost.NinetyDivine.ShouldBeInRange(33.9, 34.1);
    [Fact] void should_know_how_many_are_done_within_the_limit() => _cost.WithinLimit.ShouldBeInRange(0.526, 0.529);
    [Fact] void should_not_be_done_before_the_certain_part_is_paid() => _cost.WithinSpent.ShouldEqual(0);
    [Fact] void should_have_one_cost_when_nothing_can_fail() =>
        (_certain.ExpectedDivine, _certain.HalfDivine, _certain.NinetyDivine, _certain.WithinLimit, _certain.WithinSpent).ShouldEqual((15d, 15d, 15d, 1d, 0d));
}
