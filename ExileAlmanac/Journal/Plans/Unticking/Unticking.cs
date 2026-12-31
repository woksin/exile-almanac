using ExileAlmanac.Journal.Plans.Listing;

namespace ExileAlmanac.Journal.Plans.Unticking;

/// <summary>Takes back a tick the player set by mistake. What the log proved cannot be taken back.</summary>
/// <param name="PlanId">The plan.</param>
/// <param name="Step">The step's place in the plan, from 0.</param>
[Command]
public record WithdrawPlanStepTick(PlanId PlanId, int Step)
{
    public Result<PlanStepTickWithdrawn, ValidationResult> Handle(SessionPlan? plan) => plan switch
    {
        null or { ClosedAt: not null } => ValidationResult.Error("This plan is closed.", [nameof(PlanId)]),
        _ when plan.Ticks.All(tick => tick.Step != Step) => ValidationResult.Error("You have not ticked off this step.", [nameof(Step)]),
        _ => new PlanStepTickWithdrawn(Step)
    };
}

/// <summary>The player took back a tick.</summary>
/// <param name="Step">The step's place in the plan, from 0.</param>
[EventType("plan-step-tick-withdrawn")]
public record PlanStepTickWithdrawn(int Step);
