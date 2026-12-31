using ExileAlmanac.Workbench.Crafts.Abandoning;
using ExileAlmanac.Workbench.Crafts.Planning;

namespace ExileAlmanac.Workbench.Crafts.Plans;

/// <summary>What the player means to do on a craft. It has the identity of the craft, also before that starts.</summary>
/// <param name="Id">The craft.</param>
/// <param name="League">The league.</param>
/// <param name="Goal">What the player wants to make.</param>
/// <param name="BaseDivine">What the base item costs.</param>
/// <param name="StopDivine">Where the player means to stop, base included; 0 for no limit.</param>
/// <param name="Steps">The steps, in order.</param>
/// <param name="PlannedAt">When the plan was made.</param>
/// <param name="BuyDivine">What the finished item costs to buy, if the player said.</param>
[ReadModel]
public record CraftPlan(CraftId Id, string League, string Goal, double BaseDivine, double StopDivine, PlannedStep[] Steps, DateTimeOffset PlannedAt, double? BuyDivine = null)
{
    /// <summary>The plans in a league, the latest first.</summary>
    /// <param name="league">The league.</param>
    /// <param name="models">The read models.</param>
    /// <returns>The plans, again after every change.</returns>
    public static ISubject<IEnumerable<CraftPlan>> PlansInLeague(string league, IReadModels models) =>
        models.Observe<CraftPlan>().Select(plans => (IEnumerable<CraftPlan>)[.. plans.Where(plan => plan.League == league).OrderByDescending(plan => plan.PlannedAt)]).AsLiveQuery();

    public static CraftPlan Reduce(CraftPlanned planned, CraftPlan? current, EventContext context) =>
        new(Guid.Parse(context.EventSourceId.Value), planned.League, planned.Goal, planned.BaseDivine, planned.StopDivine, planned.Steps, planned.PlannedAt, planned.BuyDivine);

    public static CraftPlan? Reduce(CraftPlanAbandoned abandoned, CraftPlan? current) => null;
}
