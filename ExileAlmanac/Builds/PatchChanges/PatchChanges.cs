using System.Text.Json;
using ExileAlmanac.Builds.Listing;
using ExileAlmanac.Builds.TreeFromLog;

namespace ExileAlmanac.Builds.PatchChanges;

/// <summary>A passive at the other end of a connection, named as it was in that export.</summary>
public record PassiveConnection(int Number, string Name);

/// <summary>What one patch changed about a passive.</summary>
public record PassiveChange(
    int Number, string NameBefore, string NameAfter, string[] StatsBefore, string[] StatsAfter, string KindBefore, string KindAfter,
    bool IsNew, bool IsGone, PassiveConnection[] ConnectionsAdded, PassiveConnection[] ConnectionsRemoved);

/// <summary>Where a patch comparison came from. Published is the export date, not the release date.</summary>
public record TreePatch(string Name, string Commit, DateTimeOffset Published, int[] Mine);

/// <summary>What an export changed since the previous one.</summary>
public record PassivePatch(string Name, string Commit, DateTimeOffset Published, PassiveChange[] Changes);

/// <summary>A patch browser only downloads the results for the patch the player opens.</summary>
[ReadModel]
public record PatchResults(PassiveChange[] Changes)
{
    /// <summary>Finds changed passives in one export by their old or new name, stat or number.</summary>
    public static ISubject<IEnumerable<PatchResults>> ChangesInPatch(string commit, string? search = null) =>
        Observable.Return((IEnumerable<PatchResults>)[new PatchResults(PatchCatalog.Search(commit, search ?? string.Empty))])
            .Concat(Observable.Never<IEnumerable<PatchResults>>()).AsLiveQuery();
}

/// <summary>Which patches came after a snapshot, and what they changed on that tree.</summary>
[ReadModel]
public record PatchReport(PassivePatch[] After, TreePatch[] Earlier)
{
    /// <summary>Compares one version, or the latest save when no version is named.</summary>
    public static ISubject<IEnumerable<PatchReport>> ChangesToVersion(string character, Guid version, IReadModels models) =>
        models.Observe<BuildVersion>().Select(versions => PatchCatalog.ForVersion(versions, character, version)).AsLiveQuery();

    /// <summary>Compares one step of the tree inferred from the game log.</summary>
    public static ISubject<IEnumerable<PatchReport>> ChangesToLoggedStep(string character, int step, IReadModels models) =>
        LoggedTree.Observe(character, models).Select(tree => (IEnumerable<PatchReport>)(tree.Clicks > 0 && step >= 0 && step < tree.Steps.Length
            ? [PatchCatalog.For(tree.Steps[step].At, tree.Steps[step].Passives)] : [])).AsLiveQuery();
}

/// <summary>The bundled history of GGG's own exports. See docs/passive-tree.md.</summary>
static class PatchCatalog
{
    static readonly PassivePatch[] _patches = Read();

    internal static IEnumerable<PatchReport> ForVersion(IEnumerable<BuildVersion> versions, string character, Guid version)
    {
        var saved = versions.Where(candidate => candidate.Character == character && (version == Guid.Empty || candidate.Id.Value == version))
            .OrderByDescending(candidate => candidate.SavedAt).ThenByDescending(candidate => candidate.Id.Value).FirstOrDefault();
        return saved is null ? [] : [For(saved.SavedAt, saved.Build.Passives)];
    }

    internal static IEnumerable<PassivePatch> PublishedAfter(DateTimeOffset at) => _patches.Where(patch => patch.Published > at);

    internal static PatchReport For(DateTimeOffset at, AllocatedPassive[] passives) => For(at, passives, _patches);

    internal static PatchReport For(DateTimeOffset at, AllocatedPassive[] passives, IEnumerable<PassivePatch> patches)
    {
        var taken = passives.Select(passive => passive.Id).ToHashSet();
        var ordered = patches.OrderByDescending(patch => patch.Published).ToArray();
        return new(
            [.. ordered.Where(patch => patch.Published > at).Select(patch => patch with { Changes = Ordered(patch.Changes.Where(change => taken.Contains(change.Number))) })],
            [.. ordered.Where(patch => patch.Published <= at).Select(patch => new TreePatch(patch.Name, patch.Commit, patch.Published,
                [.. patch.Changes.Where(change => taken.Contains(change.Number)).Select(change => change.Number)]))]);
    }

    internal static PassiveChange[] Ordered(IEnumerable<PassiveChange> changes) =>
        [.. changes.OrderByDescending(change => change.IsGone).ThenByDescending(change => change.ConnectionsRemoved.Length > 0)
            .ThenByDescending(change => !change.StatsBefore.SequenceEqual(change.StatsAfter))
            .ThenBy(change => change.NameAfter.Length > 0 ? change.NameAfter : change.NameBefore, StringComparer.OrdinalIgnoreCase)
            .ThenBy(change => change.Number)];

    internal static PassiveChange[] Search(string commit, string search)
    {
        var patch = _patches.FirstOrDefault(candidate => candidate.Commit == commit);
        if (patch is null) return [];
        var words = search.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return Ordered(patch.Changes.Where(change => Matches(change, words)));
    }

    static bool Matches(PassiveChange change, string[] words)
    {
        if (words.Length == 0) return true;
        var lines = new[] { change.NameBefore, change.NameAfter, change.Number.ToString(System.Globalization.CultureInfo.InvariantCulture) }
            .Concat(change.StatsBefore).Concat(change.StatsAfter);
        return words.All(word => lines.Any(line => line.Contains(word, StringComparison.OrdinalIgnoreCase)));
    }

    static PassivePatch[] Read()
    {
        using var stream = typeof(PatchCatalog).Assembly.GetManifestResourceStream("ExileAlmanac.Builds.Data.tree-changes.json")!;
        return JsonSerializer.Deserialize<PassivePatch[]>(stream, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
    }
}
