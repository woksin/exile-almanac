using ExileAlmanac.Journal.Plans.Listing;

namespace ExileAlmanac.Journal.Plans.Ticking;

/// <summary>Ticks off a step the log cannot prove.</summary>
/// <param name="PlanId">The plan.</param>
/// <param name="Step">The step's place in the plan, from 0.</param>
[Command]
public record TickPlanStep(PlanId PlanId, int Step)
{
    public Result<PlanStepTicked, ValidationResult> Handle(SessionPlan? plan, TimeProvider clock) => plan switch
    {
        null or { ClosedAt: not null } => ValidationResult.Error("This plan is closed.", [nameof(PlanId)]),
        _ when Step < 0 || Step >= plan.Steps.Length => ValidationResult.Error("The plan has no such step.", [nameof(Step)]),
        _ when plan.Ticks.Any(tick => tick.Step == Step) => ValidationResult.Error("This step is already ticked off.", [nameof(Step)]),
        _ => new PlanStepTicked(Step, clock.GetUtcNow())
    };
}

[EventType("plan-step-ticked")]
public record PlanStepTicked(int Step, DateTimeOffset TickedAt);
