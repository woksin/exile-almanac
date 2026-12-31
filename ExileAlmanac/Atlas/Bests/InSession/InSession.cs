using ExileAlmanac.Atlas.Runs.Listing;
using ExileAlmanac.Campaign.Splits;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Atlas.Bests.InSession;

/// <summary>An area the player got through faster in one session than ever before it.</summary>
/// <param name="Id">The area's code.</param>
/// <param name="AreaName">The area.</param>
/// <param name="Kind">The kind of place.</param>
/// <param name="Seconds">The new best time.</param>
/// <param name="EarlierSeconds">The best before the session.</param>
/// <param name="EarlierTimes">How many times that was the best of.</param>
[ReadModel]
public record NewBest(string Id, string AreaName, AreaKind Kind, int Seconds, int EarlierSeconds, int EarlierTimes)
{
    /// <summary>The new bests of one session. The first time in an area has nothing to beat and is not one.</summary>
    /// <param name="sessionId">The session.</param>
    /// <param name="models">The read models.</param>
    /// <returns>The bests, again after every change.</returns>
    public static ISubject<IEnumerable<NewBest>> NewBestsInSession(Guid sessionId, IReadModels models) =>
        Timeline.Observe(models).CombineLatest(models.Observe<TimeMark>(), (visits, marks) => Build(sessionId, visits, marks)).AsLiveQuery();

    internal static IEnumerable<NewBest> Build(Guid sessionId, Visit[] visits, IEnumerable<TimeMark> marks)
    {
        Visit[] session = [.. visits.Where(visit => visit.SessionId.Value == sessionId)];
        if (session.Length == 0)
            return [];

        TimeMark[] all = [.. marks];
        var times = MapRun.Build(visits, [], [], all).Where(run => run.Standing.MayBeBest()).Select(run => new Timed(run.AreaCode, run.AreaName, AreaKind.Map, run.EndedAt, run.Seconds))
            .Concat(CharacterCampaign.Build(visits, all).SelectMany(campaign => campaign.Areas).Where(area => area.Standing.MayBeBest())
                .Select(area => new Timed(area.Area.Code, area.Area.Name, area.Area.Kind, area.EndedAt, area.Seconds)));
        return [.. times.GroupBy(time => time.Code).SelectMany(area => Beaten([.. area], session[0].EnteredAt, session[^1].LeftAt))];
    }

    static IEnumerable<NewBest> Beaten(Timed[] times, DateTimeOffset from, DateTimeOffset to)
    {
        Timed[] earlier = [.. times.Where(time => time.EndedAt <= from)];
        var fastest = times.Where(time => time.EndedAt > from && time.EndedAt <= to).MinBy(time => time.Seconds);
        if (fastest is null || earlier.Length == 0)
            yield break;

        var before = earlier.Min(time => time.Seconds);
        if (fastest.Seconds < before)
            yield return new(fastest.Code, fastest.Name, fastest.Kind, fastest.Seconds, before, earlier.Length);
    }

    sealed record Timed(string Code, string Name, AreaKind Kind, DateTimeOffset EndedAt, int Seconds);
}
