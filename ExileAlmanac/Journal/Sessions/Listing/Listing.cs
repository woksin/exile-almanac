using ExileAlmanac.Journal.Areas;

namespace ExileAlmanac.Journal.Sessions.Listing;

/// <summary>One play session at a glance.</summary>
[ReadModel]
public record SessionSummary(
    Guid Id, DateTimeOffset StartedAt, DateTimeOffset EndedAt, string[] Characters, bool CharacterAssumed,
    int Areas, int Maps, int Deaths, int LevelsGained, int HighestLevel,
    int CampaignSeconds, int MapSeconds, int TownSeconds, int OtherSeconds)
{
    /// <summary>Every session with at least one area, newest first.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>The sessions, again after every change.</returns>
    public static ISubject<IEnumerable<SessionSummary>> AllSessions(IReadModels models) =>
        Timeline.Observe(models).Select(SummarizeAll).AsLiveQuery();

    internal static IEnumerable<SessionSummary> SummarizeAll(Visit[] visits) =>
        [.. visits.GroupBy(visit => visit.SessionId.Value).Select(Summarize).OrderByDescending(session => session.StartedAt)];

    static SessionSummary Summarize(IGrouping<Guid, Visit> session)
    {
        var visits = session.ToArray();
        return new(
            session.Key, visits[0].EnteredAt, visits[^1].LeftAt,
            [.. visits.Select(visit => visit.Character).Where(name => name.Length > 0).Distinct()], visits.All(visit => visit.CharacterAssumed),
            visits.Count(visit => visit.Area.Kind is not (AreaKind.Town or AreaKind.Hideout)),
            visits.Where(visit => visit.Area.Kind == AreaKind.Map).Select(visit => (visit.Area.Code, visit.Instance)).Distinct().Count(),
            visits.Sum(visit => visit.Deaths.Length), visits.Sum(visit => visit.Levels.Length), visits.Max(visit => visit.CharacterLevel),
            Seconds(visits, AreaKind.Campaign, AreaKind.Trial), Seconds(visits, AreaKind.Map, AreaKind.Endgame),
            Seconds(visits, AreaKind.Town, AreaKind.Hideout), Seconds(visits, AreaKind.Unknown));
    }

    static int Seconds(Visit[] visits, params AreaKind[] kinds) =>
        (int)visits.Where(visit => kinds.Contains(visit.Area.Kind)).Sum(visit => visit.Duration.TotalSeconds);
}

/// <summary>One stay in one area, as the session screen shows it.</summary>
[ReadModel]
public record SessionVisit(
    string Id, string AreaCode, string AreaName, AreaKind Kind, int Act, int AreaLevel, DateTimeOffset EnteredAt, int Seconds,
    string Character, bool CharacterAssumed, int CharacterLevel, int Deaths, LevelGained[] Levels, string[] Rewards)
{
    /// <summary>The visits of one session, in order.</summary>
    /// <param name="sessionId">The session.</param>
    /// <param name="models">The read models.</param>
    /// <returns>The visits, again after every change.</returns>
    public static ISubject<IEnumerable<SessionVisit>> VisitsInSession(Guid sessionId, IReadModels models) =>
        Timeline.Observe(models)
            .Select(visits => (IEnumerable<SessionVisit>)[.. visits.Where(visit => visit.SessionId.Value == sessionId).Select(From)])
            .AsLiveQuery();

    internal static SessionVisit From(Visit visit) => new(
        $"{visit.SessionId.Value:N}:{visit.EnteredAt.ToUnixTimeSeconds()}:{visit.Area.Code}", visit.Area.Code, visit.Area.Name, visit.Area.Kind,
        visit.Area.Act, visit.AreaLevel, visit.EnteredAt, (int)visit.Duration.TotalSeconds, visit.Character, visit.CharacterAssumed,
        visit.CharacterLevel, visit.Deaths.Length, visit.Levels, [.. visit.Rewards.Select(RewardText.Plain)]);
}
