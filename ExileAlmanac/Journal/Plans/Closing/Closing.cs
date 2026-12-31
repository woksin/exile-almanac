using ExileAlmanac.Journal.Plans.Listing;

namespace ExileAlmanac.Journal.Plans.Closing;

/// <summary>Closes a plan when the player is done for now.</summary>
/// <param name="PlanId">The plan.</param>
[Command]
public record CloseSessionPlan(PlanId PlanId)
{
    public Result<SessionPlanClosed, ValidationResult> Handle(SessionPlan? plan, TimeProvider clock) => plan is { ClosedAt: null }
        ? new SessionPlanClosed(clock.GetUtcNow())
        : ValidationResult.Error("This plan is already closed.", [nameof(PlanId)]);
}

[EventType("session-plan-closed")]
public record SessionPlanClosed(DateTimeOffset ClosedAt);
