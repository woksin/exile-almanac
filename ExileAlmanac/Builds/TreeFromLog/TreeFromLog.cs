using ExileAlmanac.Builds.Listing;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Journal.Sessions.PassiveClicks;

namespace ExileAlmanac.Builds.TreeFromLog;

/// <summary>A passive the player clicked.</summary>
/// <param name="Passive">Its number in the tree, or 0 when it is not on it.</param>
/// <param name="Name">Its name.</param>
/// <param name="Level">The character's level then, or 0 when not known.</param>
/// <param name="At">When.</param>
/// <param name="SessionId">The session it happened in.</param>
public record ClickedPassive(int Passive, string Name, int Level, DateTimeOffset At, Guid SessionId);

/// <summary>The tree after the clicks at one level in one session, or after a saved version.</summary>
/// <param name="At">When it was last changed.</param>
/// <param name="Level">The level, or 0 when not known.</param>
/// <param name="SessionId">The session, or empty for a saved version.</param>
/// <param name="VersionId">The saved version, or empty for clicks.</param>
/// <param name="Picked">What was picked, also when it was taken back again.</param>
/// <param name="TakenBack">What was taken back.</param>
/// <param name="Passives">Every passive that then hung together with the start.</param>
public record LoggedTreeStep(DateTimeOffset At, int Level, Guid SessionId, Guid VersionId, ClickedPassive[] Picked, ClickedPassive[] TakenBack, AllocatedPassive[] Passives);

/// <summary>Why a click does not fit.</summary>
public enum DoubtKind
{
    /// <summary>Picked a second time without being taken back, so the first was most likely cancelled.</summary>
    PickedAgain,

    /// <summary>Taken back without being picked, so earlier clicks are missing or were read wrong.</summary>
    NeverPicked,

    /// <summary>Picked, but not joined to the rest.</summary>
    NotJoined,

    /// <summary>Picked, but the next saved version did not have it.</summary>
    NotInVersion
}

/// <summary>A click that does not fit the rest.</summary>
/// <param name="Kind">Why.</param>
/// <param name="Click">The click.</param>
public record DoubtfulClick(DoubtKind Kind, ClickedPassive Click);

/// <summary>A character's passive tree, worked out from the clicks in the game log and the saved versions.</summary>
/// <param name="Character">The character.</param>
/// <param name="Class">The class, or empty when not known.</param>
/// <param name="Ascendancy">The ascendancy, or empty when not known.</param>
/// <param name="Clicks">How many clicks on the character's tree there are.</param>
/// <param name="OffTree">How many clicks were on passives the tree does not have, such as those of the atlas.</param>
/// <param name="AssumedCharacter">How many clicks were in sessions that never name the character.</param>
/// <param name="Steps">How the tree grew, oldest first. The last is the tree now.</param>
/// <param name="Order">The passives of the tree now in the order they were picked, without those only a saved version told about.</param>
/// <param name="Doubts">The clicks that do not fit.</param>
/// <param name="VersionId">The latest saved version, or empty.</param>
/// <param name="PickedSince">What the tree has now that the latest version did not.</param>
/// <param name="GoneSince">What the latest version had that the tree does not.</param>
[ReadModel]
public record LoggedTree(
    string Character, string Class, string Ascendancy, int Clicks, int OffTree, int AssumedCharacter, LoggedTreeStep[] Steps, ClickedPassive[] Order,
    DoubtfulClick[] Doubts, Guid VersionId, int[] PickedSince, int[] GoneSince)
{
    /// <summary>The tree the log tells of, or nothing when it has no clicks for the character.</summary>
    /// <param name="character">The character.</param>
    /// <param name="models">The read models.</param>
    /// <returns>The tree, again after every change.</returns>
    public static ISubject<IEnumerable<LoggedTree>> TreeByLog(string character, IReadModels models) =>
        Observe(character, models).Select(tree => (IEnumerable<LoggedTree>)(tree is { Clicks: > 0 } ? [tree] : [])).AsLiveQuery();

    internal static IObservable<LoggedTree> Observe(string character, IReadModels models) =>
        Timeline.Observe(models).CombineLatest(
            models.Observe<SessionPassiveClicks>(), models.Observe<BuildVersion>(), (visits, clicks, versions) => TreeReplay.Of(character, visits, clicks, versions));
}
