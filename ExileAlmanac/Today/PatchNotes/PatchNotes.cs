using ExileAlmanac.Builds.Listing;
using ExileAlmanac.Builds.PatchChanges;
using ExileAlmanac.Journal.Characters.Listing;

namespace ExileAlmanac.Today.PatchNotes;

/// <summary>A patch changed passives in the latest build the player saved.</summary>
[ReadModel]
public record PatchNote(string Name, string Commit, int Count, string Character, Guid Version)
{
    /// <summary>One line per patch that changed a passive in the latest save of a claimed character.</summary>
    public static ISubject<IEnumerable<PatchNote>> PatchesToNotice(IReadModels models) =>
        models.Observe<BuildVersion>().CombineLatest(models.Observe<ClaimedCharacter>(), PatchNotes.For).AsLiveQuery();
}

static class PatchNotes
{
    internal static IEnumerable<PatchNote> For(IEnumerable<BuildVersion> versions, IEnumerable<ClaimedCharacter> claims)
    {
        var names = claims.Where(claim => !claim.Released).Select(claim => claim.Id.Value).ToHashSet();
        var latest = versions.Where(version => names.Contains(version.Character)).OrderByDescending(version => version.SavedAt)
            .ThenByDescending(version => version.Id.Value).FirstOrDefault();
        return latest is null ? [] : PatchCatalog.For(latest.SavedAt, latest.Build.Passives).After.Where(patch => patch.Changes.Length > 0)
            .Select(patch => new PatchNote(patch.Name, patch.Commit, patch.Changes.Length, latest.Character, latest.Id.Value));
    }
}
