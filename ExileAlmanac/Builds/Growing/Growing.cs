using ExileAlmanac.Builds.Listing;

namespace ExileAlmanac.Builds.Growing;

/// <summary>The passives a version of a build has taken, to draw on the tree.</summary>
/// <param name="Id">The version.</param>
/// <param name="UsedFrom">When the character began to play like this.</param>
/// <param name="Level">The level in the code.</param>
/// <param name="Class">The class.</param>
/// <param name="Ascendancy">The ascendancy, or empty.</param>
/// <param name="TreeVersion">The passive tree the code was made for, or empty.</param>
/// <param name="Passives">Every passive in the code, where the class and ascendancy start included.</param>
[ReadModel]
public record GrownTree(Guid Id, DateTimeOffset UsedFrom, int Level, string Class, string Ascendancy, string TreeVersion, AllocatedPassive[] Passives)
{
    /// <summary>How a character's passive tree grew, oldest version first.</summary>
    /// <param name="character">The character.</param>
    /// <param name="models">The read models.</param>
    /// <returns>The trees, again after every change.</returns>
    public static ISubject<IEnumerable<GrownTree>> TreesOfCharacter(string character, IReadModels models) =>
        models.Observe<BuildVersion>().Select(versions => (IEnumerable<GrownTree>)[.. versions
            .Where(version => version.Character == character).OrderBy(version => version.UsedFrom).ThenBy(version => version.SavedAt)
            .Select(version => new GrownTree(
                version.Id.Value, version.UsedFrom, version.Build.Level, version.Build.Class, version.Build.Ascendancy, version.Build.TreeVersion, version.Build.Passives))]).AsLiveQuery();
}
