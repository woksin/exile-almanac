using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Characters.Listing;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Journal.Sessions.Listing;

namespace ExileAlmanac.Journal.Now;

/// <summary>Where the player is, or was last seen.</summary>
/// <param name="Id">The last session.</param>
/// <param name="Ongoing">Whether that session has not ended yet.</param>
/// <param name="SessionStartedAt">When it started.</param>
/// <param name="Character">Who is played, or empty when not known.</param>
/// <param name="CharacterLevel">The character's level, or 0 when not known.</param>
/// <param name="AreaName">The area.</param>
/// <param name="Kind">The kind of place.</param>
/// <param name="AreaLevel">The area's monster level.</param>
/// <param name="EnteredAt">When the area was entered.</param>
/// <param name="Areas">Areas entered this session, towns and hideouts aside.</param>
/// <param name="Deaths">Deaths this session.</param>
/// <param name="Levels">Levels gained this session.</param>
[ReadModel]
public record Whereabouts(
    Guid Id, bool Ongoing, DateTimeOffset SessionStartedAt, string Character, int CharacterLevel,
    string AreaName, AreaKind Kind, int AreaLevel, DateTimeOffset EnteredAt, int Areas, int Deaths, int Levels)
{
    /// <summary>The player's whereabouts; empty until something was recorded.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>At most one, again after every change.</returns>
    public static ISubject<IEnumerable<Whereabouts>> CurrentWhereabouts(IReadModels models) =>
        models.Observe<PlaySession>().CombineLatest(models.Observe<ClaimedCharacter>(), Locate).AsLiveQuery();

    internal static IEnumerable<Whereabouts> Locate(IEnumerable<PlaySession> sessions, IEnumerable<ClaimedCharacter> claims)
    {
        var all = sessions.ToArray();
        var visits = Timeline.Build(all, claims);
        if (visits.Length == 0)
            return [];

        var last = visits[^1];
        var session = visits.Where(visit => visit.SessionId == last.SessionId).ToArray();
        return
        [
            new(
                last.SessionId.Value, all.First(candidate => candidate.Id == last.SessionId).EndedAt is null, session[0].EnteredAt,
                last.Character, last.CharacterLevel, last.Area.Name, last.Area.Kind, last.AreaLevel, last.EnteredAt,
                session.Count(visit => visit.Area.Kind is not (AreaKind.Town or AreaKind.Hideout)),
                session.Sum(visit => visit.Deaths.Length), session.Sum(visit => visit.Levels.Length))
        ];
    }
}
