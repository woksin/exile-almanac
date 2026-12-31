using ExileAlmanac.Journal.Plans.Closing;
using ExileAlmanac.Journal.Plans.Planning;
using ExileAlmanac.Journal.Plans.Ticking;
using ExileAlmanac.Journal.Plans.Unticking;

namespace ExileAlmanac.Journal.Plans.Listing;

/// <summary>A step the player ticked off.</summary>
/// <param name="Step">Its place in the plan, from 0.</param>
/// <param name="At">When.</param>
public record StepTick(int Step, DateTimeOffset At);

/// <summary>What the player planned and ticked off. What the log proves is worked out in <see cref="PlanProgress"/>.</summary>
/// <param name="Id">The plan.</param>
/// <param name="PlannedAt">When it was made.</param>
/// <param name="Minutes">How long the player had.</param>
/// <param name="Steps">What they wanted.</param>
/// <param name="Ticks">What they ticked off themselves.</param>
/// <param name="ClosedAt">When they closed it.</param>
[ReadModel]
public record SessionPlan(PlanId Id, DateTimeOffset PlannedAt, int Minutes, PlannedStep[] Steps, StepTick[] Ticks, DateTimeOffset? ClosedAt)
{
    /// <summary>The longest a plan covers. The almanac's own cut-off, so a plan nobody closed does not collect the next day's play.</summary>
    internal const int LongestHours = 12;

    public static SessionPlan Reduce(SessionPlanned planned, SessionPlan? current, EventContext context) =>
        new(Guid.Parse(context.EventSourceId.Value), planned.PlannedAt, planned.Minutes, planned.Steps, [], null);

    public static SessionPlan? Reduce(PlanStepTicked ticked, SessionPlan? current) =>
        current is null ? null : current with { Ticks = [.. current.Ticks, new(ticked.Step, ticked.TickedAt)] };

    public static SessionPlan? Reduce(PlanStepTickWithdrawn withdrawn, SessionPlan? current) =>
        current is null ? null : current with { Ticks = [.. current.Ticks.Where(tick => tick.Step != withdrawn.Step)] };

    public static SessionPlan? Reduce(SessionPlanClosed closed, SessionPlan? current) =>
        current is null ? null : current with { ClosedAt = closed.ClosedAt };
}
