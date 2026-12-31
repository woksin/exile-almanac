using ExileAlmanac.Builds.TreePlans.Listing;

namespace ExileAlmanac.Builds.TreePlans.Dropping;

/// <summary>Puts a plan away.</summary>
/// <param name="TreePlanId">The plan.</param>
[Command]
public record DropTreePlan(TreePlanId TreePlanId)
{
    public Result<TreePlanDropped, ValidationResult> Handle(TreePlan? plan) => plan is not null
        ? new TreePlanDropped()
        : ValidationResult.Error("This plan was already put away.", [nameof(TreePlanId)]);
}

[EventType("tree-plan-dropped")]
public record TreePlanDropped;
