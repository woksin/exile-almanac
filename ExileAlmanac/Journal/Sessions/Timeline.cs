using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Characters.Listing;
using ExileAlmanac.Journal.Sessions.Listing;
using ExileAlmanac.Journal.Sessions.Recording;

namespace ExileAlmanac.Journal.Sessions;

/// <summary>A level gained during a visit.</summary>
public record LevelGained(int Level, string Class, DateTimeOffset At);

/// <summary>One stay in one area, with what happened there.</summary>
/// <param name="SessionId">The session it belongs to.</param>
/// <param name="Area">Where.</param>
/// <param name="AreaLevel">The monster level the log reported.</param>
/// <param name="Instance">The instance's seed.</param>
/// <param name="EnteredAt">When it began.</param>
/// <param name="LeftAt">When the next area began or the session ended.</param>
/// <param name="Character">Who was playing, or empty when no claimed character is known yet.</param>
/// <param name="CharacterAssumed">Whether the character comes from a nearby session because this one never names one.</param>
/// <param name="CharacterLevel">The character's level when leaving, or 0 when not known.</param>
/// <param name="Deaths">When the character died here.</param>
/// <param name="Levels">Levels gained here.</param>
/// <param name="Rewards">Permanent rewards received here, as the log words them.</param>
public record Visit(
    PlaySessionId SessionId, Area Area, int AreaLevel, long Instance, DateTimeOffset EnteredAt, DateTimeOffset LeftAt,
    string Character, bool CharacterAssumed, int CharacterLevel, DateTimeOffset[] Deaths, LevelGained[] Levels, string[] Rewards)
{
    /// <summary>Gets how long the stay lasted.</summary>
    public TimeSpan Duration => LeftAt - EnteredAt;
}

/// <summary>One reward notice in the log, with the area and character it can be placed with.</summary>
internal record RewardNotice(PlaySessionId SessionId, int VisitIndex, string AreaCode, string Character, string Text, DateTimeOffset At);

/// <summary>
/// Turns recorded sessions into visits. The log never says who is being played when an area loads, so the character is
/// the one the session last named; before the first mention it is the one named next, and in a session that names nobody
/// it is the one played before, marked as assumed.
/// </summary>
public static class Timeline
{
    /// <summary>Builds the visits of every session, oldest first.</summary>
    /// <param name="sessions">The recorded sessions.</param>
    /// <param name="claims">The claimed names.</param>
    /// <returns>The visits.</returns>
    public static Visit[] Build(IEnumerable<PlaySession> sessions, IEnumerable<ClaimedCharacter> claims)
        => Build(sessions, claims, null);

    internal static Visit[] Build(IEnumerable<PlaySession> sessions, IEnumerable<ClaimedCharacter> claims, List<RewardNotice>? rewards)
    {
        var own = claims.Where(claim => !claim.Released).Select(claim => claim.Id.Value).ToHashSet(StringComparer.Ordinal);
        var levels = new Dictionary<string, int>(StringComparer.Ordinal);
        var visits = new List<Visit>();
        var previous = string.Empty;
        foreach (var session in sessions.OrderBy(session => session.StartedAt))
            previous = AddSession(session, own, levels, visits, previous, rewards);
        return [.. visits];
    }

    /// <summary>Observes the visits of every session.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>The visits, again after every change.</returns>
    public static IObservable<Visit[]> Observe(IReadModels models) =>
        models.Observe<PlaySession>().CombineLatest(models.Observe<ClaimedCharacter>(), Build);

    static string AddSession(PlaySession session, HashSet<string> own, Dictionary<string, int> levels, List<Visit> visits, string previous, List<RewardNotice>? rewards)
    {
        // Entries about names that are not (or no longer) claimed say nothing about the player.
        var entries = session.Entries.Where(entry => entry.Kind == PlayEntryKind.Area || entry.Subject.Length == 0 || own.Contains(entry.Subject)).ToArray();
        var named = entries.FirstOrDefault(entry => entry.Kind != PlayEntryKind.Area && entry.Subject.Length > 0)?.Subject;
        var character = named ?? previous;
        if (rewards is not null)
            ReadRewards(entries.TakeWhile(entry => entry.Kind != PlayEntryKind.Area), rewards, session.Id, -1, string.Empty, character);
        for (var index = 0; index < entries.Length; index++)
        {
            if (entries[index].Kind != PlayEntryKind.Area)
                continue;

            var end = index + 1;
            while (end < entries.Length && entries[end].Kind != PlayEntryKind.Area)
                end++;

            var here = entries[(index + 1)..end];
            character = here.LastOrDefault(entry => entry.Subject.Length > 0)?.Subject ?? character;
            var gained = here.Where(entry => entry.Kind == PlayEntryKind.Level && entry.Subject == character)
                .Select(entry => new LevelGained(entry.Number, entry.Detail, entry.At)).ToArray();
            if (gained.Length > 0)
                levels[character] = gained[^1].Level;

            if (rewards is not null)
                ReadRewards(here, rewards, session.Id, visits.Count, entries[index].Subject, character);
            visits.Add(new(
                session.Id, AreaCatalog.Find(entries[index].Subject), entries[index].Number, entries[index].Instance,
                entries[index].At, end < entries.Length ? entries[end].At : session.LastSeenAt,
                character, named is null, levels.GetValueOrDefault(character),
                [.. here.Where(entry => entry.Kind == PlayEntryKind.Death).Select(entry => entry.At)],
                gained,
                [.. here.Where(entry => entry.Kind == PlayEntryKind.Reward).Select(entry => entry.Detail)]));
        }
        return character;
    }

    static void ReadRewards(IEnumerable<PlayEntry> entries, List<RewardNotice> rewards, PlaySessionId session, int visitIndex, string area, string character)
    {
        foreach (var entry in entries.Where(entry => entry.Kind == PlayEntryKind.Reward))
            rewards.Add(new(session, visitIndex, area, entry.Subject.Length > 0 ? entry.Subject : character, entry.Detail, entry.At));
    }
}
