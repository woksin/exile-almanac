using ExileAlmanac.Builds.Listing;
using ExileAlmanac.Builds.PatchChanges;
using ExileAlmanac.Builds.TreeFromLog;
using ExileAlmanac.Builds.TreePlans.Listing;

namespace ExileAlmanac.Builds.TreePlans.Progress;

/// <summary>How much of a kept plan a later version has taken.</summary>
/// <param name="Id">The plan.</param>
/// <param name="Taken">The passives of its route that the version has.</param>
/// <param name="Planned">The passives on its route.</param>
/// <param name="Version">The number of the version on the timeline, or 0 when none after the plan took any.</param>
[ReadModel]
public record TreePlanProgress(Guid Id, int Taken, int Planned, int Version)
{
    /// <summary>Gets the passives of its route that were picked after the plan was kept, going by the clicks in the game log.</summary>
    public int[] PickedByLog { get; init; } = [];

    /// <summary>Gets the patches that changed the planned route.</summary>
    public PlanPatchNotice[] PatchNotices { get; init; } = [];

    /// <summary>The progress of every plan for a character.</summary>
    /// <param name="character">The character.</param>
    /// <param name="models">The read models.</param>
    /// <returns>The progress, again after every change.</returns>
    public static ISubject<IEnumerable<TreePlanProgress>> ProgressOfCharacter(string character, IReadModels models) =>
        models.Observe<TreePlan>().CombineLatest(models.Observe<BuildVersion>(), LoggedTree.Observe(character, models), (plans, versions, tree) => (IEnumerable<TreePlanProgress>)[.. plans
            .Where(plan => plan.Character == character).Select(plan => Of(plan, versions) with
            {
                PickedByLog = ByLog(plan, tree),
                PatchNotices = PlanPatchNotice.SinceKept(plan, PatchCatalog.PublishedAfter(plan.KeptAt))
            })]).AsLiveQuery();

    /// <summary>Finds the version saved after the plan that has most of it, the first of them when several have as much.</summary>
    /// <param name="plan">The plan.</param>
    /// <param name="versions">The saved versions.</param>
    /// <returns>The progress.</returns>
    public static TreePlanProgress Of(TreePlan plan, IEnumerable<BuildVersion> versions)
    {
        var best = versions.Where(version => version.Character == plan.Character).OrderBy(version => version.UsedFrom).ThenBy(version => version.SavedAt)
            .Select((version, index) => (Number: index + 1, Version: version))
            .Where(numbered => numbered.Version.SavedAt > plan.KeptAt && numbered.Version.Build.Class == plan.Class)
            .Select(numbered => (numbered.Number, Taken: TakenBy(plan, numbered.Version)))
            .OrderByDescending(numbered => numbered.Taken).ThenBy(numbered => numbered.Number).FirstOrDefault();
        return new(plan.Id.Value, best.Taken, plan.Planned.Length, best.Taken > 0 ? best.Number : 0);
    }

    /// <summary>Finds the planned passives that the log says were picked since the plan was kept and are still in the tree.</summary>
    /// <param name="plan">The plan.</param>
    /// <param name="tree">The tree by the log.</param>
    /// <returns>The passives, in the plan's order.</returns>
    internal static int[] ByLog(TreePlan plan, LoggedTree tree)
    {
        var picked = tree.Order.Where(click => click.At > plan.KeptAt).Select(click => click.Passive).ToHashSet();
        return [.. plan.Planned.Where(planned => CharacterTree.Spot(planned.Id) is { } spot && picked.Contains(spot)).Select(planned => planned.Id)];
    }

    static int TakenBy(TreePlan plan, BuildVersion version)
    {
        var passives = version.Build.Passives.Select(passive => passive.Id).ToHashSet();
        return plan.Planned.Count(planned => passives.Contains(planned.Id) || (planned.OtherId != 0 && passives.Contains(planned.OtherId)));
    }
}
