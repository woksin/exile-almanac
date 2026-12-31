using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Journal.Characters.Listing;

/// <summary>A point on a character's level curve.</summary>
/// <param name="Level">The level reached.</param>
/// <param name="At">When.</param>
/// <param name="PlayedSeconds">How long the character had been played by then.</param>
/// <param name="AreaName">Where.</param>
public record LevelPoint(int Level, DateTimeOffset At, int PlayedSeconds, string AreaName);

/// <summary>One of the player's characters, as far as the log tells.</summary>
[ReadModel]
public record CharacterSummary(
    string Id, string Class, int Level, int Deaths, int PlayedSeconds, int TownSeconds, int Maps,
    DateTimeOffset? FirstSeenAt, DateTimeOffset? LastSeenAt, string LastArea, LevelPoint[] Curve)
{
    /// <summary>The claimed characters, most recently played first.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>The characters, again after every change.</returns>
    public static ISubject<IEnumerable<CharacterSummary>> MyCharacters(IReadModels models) =>
        Timeline.Observe(models).CombineLatest(models.Observe<ClaimedCharacter>(), Summarize).AsLiveQuery();

    internal static IEnumerable<CharacterSummary> Summarize(Visit[] visits, IEnumerable<ClaimedCharacter> claims)
    {
        var played = visits.ToLookup(visit => visit.Character);
        return [.. claims.Where(claim => !claim.Released).Select(claim => From(claim.Id.Value, [.. played[claim.Id.Value]]))
            .OrderByDescending(character => character.LastSeenAt).ThenBy(character => character.Id, StringComparer.Ordinal)];
    }

    static CharacterSummary From(string name, Visit[] visits)
    {
        var curve = new List<LevelPoint>();
        var before = TimeSpan.Zero;
        foreach (var visit in visits)
        {
            curve.AddRange(visit.Levels.Select(gained =>
                new LevelPoint(gained.Level, gained.At, (int)(before + (gained.At - visit.EnteredAt)).TotalSeconds, visit.Area.Name)));
            before += visit.Duration;
        }

        return new(
            name, visits.SelectMany(visit => visit.Levels).LastOrDefault()?.Class ?? string.Empty, visits.LastOrDefault()?.CharacterLevel ?? 0,
            visits.Sum(visit => visit.Deaths.Length), (int)before.TotalSeconds,
            (int)visits.Where(visit => visit.Area.Kind is AreaKind.Town or AreaKind.Hideout).Sum(visit => visit.Duration.TotalSeconds),
            visits.Where(visit => visit.Area.Kind == AreaKind.Map).Select(visit => (visit.Area.Code, visit.Instance)).Distinct().Count(),
            visits.FirstOrDefault()?.EnteredAt, visits.LastOrDefault()?.LeftAt, visits.LastOrDefault()?.Area.Name ?? string.Empty, [.. curve]);
    }
}
