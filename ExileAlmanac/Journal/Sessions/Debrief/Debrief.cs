using System.Globalization;
using ExileAlmanac.Atlas.Bests;
using ExileAlmanac.Atlas.Runs.Listing;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Characters.Listing;
using ExileAlmanac.Journal.Sessions.Listing;
using ExileAlmanac.Market.Prices.Listing;
using ExileAlmanac.Vault.Worth.Listing;

namespace ExileAlmanac.Journal.Sessions.Debrief;

/// <summary>A visit in a session or a session in a week, in play order.</summary>
public record DebriefEntry(Guid SessionId, DateTimeOffset At, string Name, int Seconds, int Deaths, int[] Levels, string[] Rewards);

/// <summary>A local, read-only account of one period of play.</summary>
[ReadModel]
public record PlayDebrief(
    string Id, string Date, string League, string[] Characters, bool CharacterUncertain, int Seconds, int Maps, int Deaths,
    DebriefEntry[] Entries, PlayComparison[] Comparisons, bool HasPriorPeriods, bool IsPartial, HeldPriceMove[] PriceMoves)
{
    /// <summary>Debriefs one session. The chosen league is used only for vault prices.</summary>
    public static ISubject<IEnumerable<PlayDebrief>> DebriefForSession(Guid sessionId, IReadModels models, string league = "") =>
        DebriefFromHistory.ForSession(models, sessionId, league);

    /// <summary>Debriefs one local Monday-to-Sunday week, using its Monday as the id.</summary>
    public static ISubject<IEnumerable<PlayDebrief>> DebriefForWeek(string weekId, IReadModels models, TimeProvider clock, string league = "") =>
        DebriefFromHistory.ForWeek(models, clock, weekId, league);
}

static class DebriefFromHistory
{
    internal static ISubject<IEnumerable<PlayDebrief>> ForSession(IReadModels models, Guid sessionId, string league) =>
        Observe(models, league, history =>
        {
            var sessions = history.Log.Visits.ToLookup(visit => visit.SessionId.Value);
            Visit[] current = [.. sessions[sessionId]];
            if (current.Length == 0)
                return [];

            var date = current[0].EnteredAt.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var open = history.Log.OpenSessions;
            var finished = sessions.Where(session => !open.Contains(session.Key));
            return [Build(new(sessionId.ToString(), date, current, IsPartial: open.Contains(sessionId)), finished, history)];
        });

    internal static ISubject<IEnumerable<PlayDebrief>> ForWeek(IReadModels models, TimeProvider clock, string weekId, string league) =>
        Observe(models, league, history =>
        {
            if (!DateOnly.TryParseExact(weekId, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) || date.DayOfWeek != DayOfWeek.Monday)
                return [];

            var weeks = history.Log.Visits.ToLookup(Monday);
            Visit[] current = [.. weeks[date]];
            if (current.Length == 0)
                return [];

            var partial = Monday(clock.GetLocalNow()) <= date;
            return [Build(new(weekId, weekId, current, IsWeek: true, IsPartial: partial), weeks, history)];
        });

    static ISubject<IEnumerable<PlayDebrief>> Observe(IReadModels models, string league, Func<DebriefHistory, IEnumerable<PlayDebrief>> build) =>
        ReadLog(models).CombineLatest(models.Observe<PriceList>(), models.Observe<VaultLedger>(), (log, prices, vaults) =>
            build(new(log, league, prices.Where(list => list.League == league), vaults.FirstOrDefault(vault => vault.Id.Value == league)?.Counts ?? [])))
            .AsLiveQuery();

    static IObservable<DebriefLog> ReadLog(IReadModels models) =>
        models.Observe<PlaySession>().CombineLatest(models.Observe<ClaimedCharacter>(), models.Observe<TimeMark>(), (sessions, claims, marks) => new DebriefLog(
            Timeline.Build(sessions, claims), sessions.Where(session => session.EndedAt is null).Select(session => session.Id.Value).ToHashSet(), [.. marks]));

    static PlayDebrief Build(DebriefPeriod period, IEnumerable<IEnumerable<Visit>> periods, DebriefHistory history)
    {
        var current = period.Visits;
        var window = new PlayWindow(current[0].EnteredAt, current.Max(visit => visit.LeftAt));
        var prior = periods.Where(visits => visits.Max(visit => visit.LeftAt) <= window.Start && visits.First().EnteredAt < window.Start)
            .TakeLast(PlayComparison.SampleSize).Select(PlayTotals.From).ToArray();
        var totals = PlayTotals.From(current);
        DebriefEntry[] entries = period.IsWeek
            ? [.. current.GroupBy(visit => visit.SessionId.Value).Select(SessionEntry)]
            : [.. current.Select(VisitEntry)];
        var runs = IdentifiedRuns(history.Log);
        return new(
            period.Id, period.Date, history.League, [.. current.Select(visit => visit.Character).Where(name => name.Length > 0).Distinct(StringComparer.Ordinal)],
            current.Any(visit => visit.CharacterAssumed || visit.Character.Length == 0), totals.Seconds, MapRun.Build(current, [], [], []).Count(), totals.Deaths,
            entries, PlayComparison.Find(totals, period.IsPartial ? [] : prior, runs, history.Log.Visits, window),
            prior.Length >= PlayComparison.MinimumSample, period.IsPartial, HeldPriceMove.During(current, history.Prices, history.Counts));
    }

    static IEnumerable<MapRun> IdentifiedRuns(DebriefLog log)
    {
        // Exclude entire runs: dropping only incomplete or assumed visits would invent a faster time.
        var uncertain = log.Visits.Where(visit => !UsesIdentifiedPlay(visit, log.OpenSessions)).ToArray();
        var uncertainRuns = MapRun.Build(uncertain, [], [], []).Select(run => run.Id).ToHashSet(StringComparer.Ordinal);
        return MapRun.Build(log.Visits, [], [], log.Marks).Where(run => run.Standing.MayBeBest() && !uncertainRuns.Contains(run.Id));
    }

    static bool UsesIdentifiedPlay(Visit visit, HashSet<Guid> openSessions) =>
        !openSessions.Contains(visit.SessionId.Value) && !visit.CharacterAssumed && visit.Character.Length > 0;

    static DebriefEntry VisitEntry(Visit visit) => new(
        visit.SessionId.Value, visit.EnteredAt, visit.Area.Name, (int)visit.Duration.TotalSeconds,
        visit.Deaths.Length, [.. visit.Levels.Select(level => level.Level)], [.. visit.Rewards.Select(RewardText.Plain)]);

    static DebriefEntry SessionEntry(IGrouping<Guid, Visit> session)
    {
        var first = session.First();
        var totals = PlayTotals.From(session);
        var area = session.FirstOrDefault(visit => visit.Area.Kind is not (AreaKind.Town or AreaKind.Hideout or AreaKind.Unknown)) ?? first;
        return new(session.Key, first.EnteredAt, area.Area.Name, totals.Seconds, totals.Deaths,
            [.. session.SelectMany(visit => visit.Levels).Select(level => level.Level)], [.. session.SelectMany(visit => visit.Rewards).Select(RewardText.Plain)]);
    }

    sealed record DebriefPeriod(string Id, string Date, Visit[] Visits, bool IsWeek = false, bool IsPartial = false);

    sealed record DebriefLog(Visit[] Visits, HashSet<Guid> OpenSessions, TimeMark[] Marks);

    sealed record DebriefHistory(DebriefLog Log, string League, IEnumerable<PriceList> Prices, VaultCount[] Counts);

    static DateOnly Monday(Visit visit) => Monday(visit.EnteredAt);

    static DateOnly Monday(DateTimeOffset at)
    {
        var day = DateOnly.FromDateTime(at.LocalDateTime);
        return day.AddDays(-(((int)day.DayOfWeek + 6) % 7));
    }
}

internal record PlayTotals(int Seconds, int Deaths)
{
    internal static PlayTotals From(IEnumerable<Visit> visits) =>
        new((int)visits.Sum(visit => visit.Duration.TotalSeconds), visits.Sum(visit => visit.Deaths.Length));
}
