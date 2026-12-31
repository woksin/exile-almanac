using ExileAlmanac.Atlas.Bests;
using ExileAlmanac.Atlas.Runs.Listing;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Recap.LookingBack;

/// <summary>One session with the finished map runs that began in it.</summary>
/// <param name="Id">The session.</param>
/// <param name="Day">The day it started, on this machine's clock.</param>
/// <param name="StartedAt">When it started.</param>
/// <param name="Visits">Where the player was.</param>
/// <param name="Runs">Runs whose time counts by the rules on the maps page.</param>
internal sealed record PlayedSession(Guid Id, DateOnly Day, DateTimeOffset StartedAt, Visit[] Visits, MapRun[] Runs)
{
    // A map's middle time means little with fewer; the debrief asks for as many.
    const int LeastRunsOfMap = 3;

    internal static PlayedSession[] Build(Visit[] visits, IEnumerable<TimeMark> marks)
    {
        var sessions = visits.GroupBy(visit => visit.SessionId.Value).Select(session => (session.Key, Visits: session.ToArray())).OrderBy(session => session.Visits[0].EnteredAt).ToArray();
        var runs = MapRun.Build(visits, [], [], marks).Where(run => run.Standing.MayBeBest())
            .ToLookup(run => sessions.LastOrDefault(session => session.Visits[0].EnteredAt <= run.StartedAt).Key);
        return [.. sessions.Select(session => new PlayedSession(
            session.Key, DateOnly.FromDateTime(session.Visits[0].EnteredAt.LocalDateTime), session.Visits[0].EnteredAt, session.Visits, [.. runs[session.Key]]))];
    }

    /// <summary>The player's middle time in each map run often enough to have one.</summary>
    internal static Dictionary<string, int> UsualMapTimes(IEnumerable<PlayedSession> sessions) => sessions.SelectMany(session => session.Runs)
        .GroupBy(run => run.AreaCode).Where(map => map.Count() >= LeastRunsOfMap)
        .ToDictionary(map => map.Key, map => TimeRules.Median(map.Select(run => run.Seconds))!.Value);

    internal static int DaysIn(IEnumerable<PlayedSession> sessions) => sessions.DistinctBy(session => session.Day).Count();

    internal static PlayedSession[] LatestDays(PlayedSession[] sessions, int days)
    {
        var kept = sessions.Select(session => session.Day).Distinct().OrderDescending().Take(days).ToHashSet();
        return [.. sessions.Where(session => kept.Contains(session.Day))];
    }
}
