using ExileAlmanac.Atlas.Runs.Listing;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Characters.Listing;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Journal.Sessions.Listing;

namespace ExileAlmanac.NowPlaying;

/// <summary>What the second screen shows about the play going on.</summary>
/// <param name="Id">The session.</param>
/// <param name="Ongoing">Whether it has not ended yet.</param>
/// <param name="SessionStartedAt">When it began.</param>
/// <param name="LastSeenAt">The last moment anything is known about.</param>
/// <param name="AreaName">The area.</param>
/// <param name="Kind">The kind of place.</param>
/// <param name="AreaLevel">Its monster level.</param>
/// <param name="EnteredAt">When it was entered.</param>
/// <param name="EarlierSeconds">Time in this same map before the player last came back to it.</param>
/// <param name="Maps">Maps this session.</param>
/// <param name="Deaths">Deaths this session.</param>
/// <param name="ShortestSeconds">The shortest earlier run of this map, or 0.</param>
/// <param name="UsualSeconds">The middle earlier run of this map, or 0.</param>
/// <param name="EarlierRuns">How many earlier runs those come from.</param>
[ReadModel]
public record SecondScreen(
    PlaySessionId Id, bool Ongoing, DateTimeOffset SessionStartedAt, DateTimeOffset LastSeenAt, string AreaName, AreaKind Kind, int AreaLevel, DateTimeOffset EnteredAt,
    int EarlierSeconds, int Maps, int Deaths, int ShortestSeconds, int UsualSeconds, int EarlierRuns)
{
    // The log does not say whether a map was finished. A run this short is most likely one that was left again at once.
    const int ShortestRun = 60;

    /// <summary>The play going on, or the last there was; empty until something was recorded.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>At most one, again after every change.</returns>
    public static ISubject<IEnumerable<SecondScreen>> CurrentPlay(IReadModels models) =>
        models.Observe<PlaySession>().CombineLatest(models.Observe<ClaimedCharacter>(), Build).AsLiveQuery();

    internal static IEnumerable<SecondScreen> Build(IEnumerable<PlaySession> sessions, IEnumerable<ClaimedCharacter> claims)
    {
        PlaySession[] all = [.. sessions];
        var visits = Timeline.Build(all, claims);
        if (visits.Length == 0)
            return [];

        var last = visits[^1];
        Visit[] session = [.. visits.Where(visit => visit.SessionId == last.SessionId)];
        MapRun[] same = last.Area.Kind == AreaKind.Map ? [.. MapRun.Build(visits, [], [], []).Where(run => run.AreaCode == last.Area.Code)] : [];
        var current = same.FirstOrDefault(run => run.EndedAt == last.LeftAt);
        int[] earlier = [.. same.Where(run => run != current && run.Seconds >= ShortestRun).Select(run => run.Seconds).Order()];
        return
        [
            new(
                last.SessionId, all.First(candidate => candidate.Id == last.SessionId).EndedAt is null, session[0].EnteredAt, last.LeftAt,
                last.Area.Name, last.Area.Kind, last.AreaLevel, last.EnteredAt, current is null ? 0 : Math.Max(0, current.Seconds - (int)last.Duration.TotalSeconds),
                MapRun.Build(session, [], [], []).Count(), session.Sum(visit => visit.Deaths.Length),
                earlier.FirstOrDefault(), earlier.Length == 0 ? 0 : earlier[earlier.Length / 2], earlier.Length)
        ];
    }
}
