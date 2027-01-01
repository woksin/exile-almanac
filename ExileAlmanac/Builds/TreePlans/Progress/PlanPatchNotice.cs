using ExileAlmanac.Builds.PatchChanges;
using ExileAlmanac.Builds.TreeFromLog;
using ExileAlmanac.Builds.TreePlans.Listing;

namespace ExileAlmanac.Builds.TreePlans.Progress;

/// <summary>A patch changed a kept route, and may have removed a passive or link it used.</summary>
public record PlanPatchNotice(string Name, string Commit, bool LostRoutePart)
{
    internal static PlanPatchNotice[] SinceKept(TreePlan plan, IEnumerable<PassivePatch> patches)
    {
        var planned = plan.Planned.SelectMany(passive => new[] { passive.Id, passive.OtherId }).Where(id => id != 0).ToHashSet();
        var dropped = plan.Dropped.Select(id => CharacterTree.Spot(id) ?? id).ToHashSet();
        var route = plan.Taken.Where(passive => !dropped.Contains(CharacterTree.Spot(passive.Id) ?? passive.Id))
            .SelectMany(passive => new[] { passive.Id, CharacterTree.Spot(passive.Id) ?? passive.Id }).Concat(planned).ToHashSet();
        if (CharacterTree.Class(plan.Class) is { } start) route.Add(start.Start);
        return [.. patches.Where(patch => patch.Published > plan.KeptAt).OrderByDescending(patch => patch.Published)
            .Select(patch => Find(patch, planned, route)).OfType<PlanPatchNotice>()];
    }

    static PlanPatchNotice? Find(PassivePatch patch, HashSet<int> planned, HashSet<int> route)
    {
        var lost = patch.Changes.Any(change => route.Contains(change.Number) &&
            (change.IsGone || change.ConnectionsRemoved.Any(link => route.Contains(link.Number))));
        return lost || patch.Changes.Any(change => planned.Contains(change.Number)) ? new(patch.Name, patch.Commit, lost) : null;
    }
}
