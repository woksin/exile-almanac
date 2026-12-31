using ExileAlmanac.Builds.Listing;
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
    /// <summary>The progress of every plan for a character.</summary>
    /// <param name="character">The character.</param>
    /// <param name="models">The read models.</param>
    /// <returns>The progress, again after every change.</returns>
    public static ISubject<IEnumerable<TreePlanProgress>> ProgressOfCharacter(string character, IReadModels models) =>
        models.Observe<TreePlan>().CombineLatest(models.Observe<BuildVersion>(), (plans, versions) => (IEnumerable<TreePlanProgress>)[.. plans
            .Where(plan => plan.Character == character).Select(plan => Of(plan, versions))]).AsLiveQuery();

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

    static int TakenBy(TreePlan plan, BuildVersion version)
    {
        var passives = version.Build.Passives.Select(passive => passive.Id).ToHashSet();
        return plan.Planned.Count(planned => passives.Contains(planned.Id) || (planned.OtherId != 0 && passives.Contains(planned.OtherId)));
    }
}
