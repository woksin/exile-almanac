using ExileAlmanac.Workbench.Crafts.Listing;
using ExileAlmanac.Workbench.Crafts.Plans;

namespace ExileAlmanac.Workbench.Crafts.Abandoning;

/// <summary>Gives up a plan before the craft started.</summary>
/// <param name="CraftId">The project.</param>
[Command]
public record AbandonPlan(CraftId CraftId)
{
    public Result<CraftPlanAbandoned, ValidationResult> Handle(CraftPlan? plan, Craft? craft) => plan is null
        ? ValidationResult.Error("This plan is already gone.", [nameof(CraftId)])
        : craft is null ? new CraftPlanAbandoned() : ValidationResult.Error("This craft has started, so its plan stays.", [nameof(CraftId)]);
}

[EventType("craft-plan-abandoned")]
public record CraftPlanAbandoned;
