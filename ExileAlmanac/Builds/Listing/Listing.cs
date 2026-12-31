using ExileAlmanac.Builds.Discarding;
using ExileAlmanac.Builds.Saving;

namespace ExileAlmanac.Builds.Listing;

/// <summary>A saved version of a character's build.</summary>
/// <param name="Id">The version.</param>
/// <param name="Character">The character.</param>
/// <param name="Build">What the code said.</param>
/// <param name="Code">The code, to copy back into Path of Building.</param>
/// <param name="Note">What the player changed and why, or empty.</param>
/// <param name="UsedFrom">When the character began to play like this.</param>
/// <param name="SavedAt">When it was saved.</param>
[ReadModel]
public record BuildVersion(BuildVersionId Id, string Character, BuildSheet Build, string Code, string Note, DateTimeOffset UsedFrom, DateTimeOffset SavedAt)
{
    /// <summary>One version with everything in it, or nothing when it was removed.</summary>
    /// <param name="version">The version.</param>
    /// <param name="models">The read models.</param>
    /// <returns>The version, again after every change.</returns>
    public static ISubject<IEnumerable<BuildVersion>> WholeVersion(Guid version, IReadModels models) =>
        models.Observe<BuildVersion>().Select(versions => (IEnumerable<BuildVersion>)[.. versions.Where(saved => saved.Id.Value == version)]).AsLiveQuery();

    public static BuildVersion Reduce(BuildSaved saved, BuildVersion? current, EventContext context) =>
        new(Guid.Parse(context.EventSourceId.Value), saved.Character, saved.Build, saved.Code, saved.Note, saved.UsedFrom, saved.SavedAt);

    public static BuildVersion? Reduce(BuildDiscarded discarded, BuildVersion? current) => null;
}
