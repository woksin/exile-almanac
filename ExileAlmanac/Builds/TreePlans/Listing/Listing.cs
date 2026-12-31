using ExileAlmanac.Builds.TreePlans.Dropping;
using ExileAlmanac.Builds.TreePlans.Keeping;

namespace ExileAlmanac.Builds.TreePlans.Listing;

/// <summary>A plan for the passive tree that the player kept.</summary>
/// <param name="Id">The plan.</param>
/// <param name="Character">The character it is for.</param>
/// <param name="Name">What the player calls it.</param>
/// <param name="Class">The class.</param>
/// <param name="Ascendancy">The ascendancy, or empty.</param>
/// <param name="Level">The level of the version it starts from, or 0 for an empty tree.</param>
/// <param name="Wanted">The passives the player is after.</param>
/// <param name="Planned">Every passive to take, the wanted ones included.</param>
/// <param name="Dropped">The passives to give up.</param>
/// <param name="Taken">The passives already taken where the plan starts.</param>
/// <param name="KeptAt">When it was kept.</param>
[ReadModel]
public record TreePlan(
    TreePlanId Id, string Character, string Name, string Class, string Ascendancy, int Level, int[] Wanted, PlannedPassive[] Planned, int[] Dropped, AllocatedPassive[] Taken, DateTimeOffset KeptAt)
{
    /// <summary>The plans for a character, the latest first.</summary>
    /// <param name="character">The character.</param>
    /// <param name="models">The read models.</param>
    /// <returns>The plans, again after every change.</returns>
    public static ISubject<IEnumerable<TreePlan>> PlansOfCharacter(string character, IReadModels models) =>
        models.Observe<TreePlan>().Select(plans => (IEnumerable<TreePlan>)[.. plans.Where(plan => plan.Character == character).OrderByDescending(plan => plan.KeptAt)]).AsLiveQuery();

    public static TreePlan Reduce(TreePlanKept kept, TreePlan? current, EventContext context) =>
        new(Guid.Parse(context.EventSourceId.Value), kept.Character, kept.Name, kept.Class, kept.Ascendancy, kept.Level, kept.Wanted, kept.Planned, kept.Dropped, kept.Taken, kept.KeptAt);

    public static TreePlan? Reduce(TreePlanDropped dropped, TreePlan? current) => null;
}
