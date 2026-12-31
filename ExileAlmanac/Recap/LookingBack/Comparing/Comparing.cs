using ExileAlmanac.Atlas.Bests;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Recap.LookingBack.Comparing;

/// <summary>Where a recent number lies against the usual range.</summary>
public enum Difference
{
    Unknown = 0,
    WithinUsual = 1,
    More = 2,
    Less = 3
}

/// <summary>One measure, recently and usually.</summary>
/// <param name="Measure">The measure.</param>
/// <param name="Title">Its name.</param>
/// <param name="Definition">What it is.</param>
/// <param name="Question">What to ask when it stands out.</param>
/// <param name="CountedIn">What the amounts are.</param>
/// <param name="Needs">What it needs before anything is said.</param>
/// <param name="Recent">The recent number, or nothing without anything to count.</param>
/// <param name="RecentAmount">How much is behind it.</param>
/// <param name="UsualLow">The low end of the usual range, or nothing with too few stretches.</param>
/// <param name="UsualHigh">The high end.</param>
/// <param name="EarlierAmount">How much is behind the range.</param>
/// <param name="Stretches">Stretches of earlier play with enough in them.</param>
/// <param name="Difference">Where the recent number lies; unknown with too little data.</param>
public record MeasuredPlay(
    PlayMeasure Measure, string Title, string Definition, string Question, string CountedIn, string Needs, double? Recent, double RecentAmount,
    double? UsualLow, double? UsualHigh, double EarlierAmount, int Stretches, Difference Difference);

/// <summary>A session, map run or death behind the number that stands out.</summary>
/// <param name="SessionId">The session it belongs to.</param>
/// <param name="At">When.</param>
/// <param name="AreaName">The area, or empty for a whole session.</param>
/// <param name="Seconds">Session time, or time in the map; 0 for a death.</param>
/// <param name="TownSeconds">Of a session, the time in town and hideout.</param>
/// <param name="UsualSeconds">The usual time in the map, or 0.</param>
/// <param name="Deaths">Deaths in a session.</param>
/// <param name="Late">Whether a death came in the last third of its session.</param>
public record PlayRecord(Guid SessionId, DateTimeOffset At, string AreaName, int Seconds, int TownSeconds, int UsualSeconds, int Deaths, bool Late);

/// <summary>Recent play against the player's own earlier play.</summary>
/// <param name="Id">The first recent day, as yyyy-MM-dd.</param>
/// <param name="RecentFrom">When the first recent session started.</param>
/// <param name="RecentDays">Recent days with play.</param>
/// <param name="EarlierFrom">When the first earlier session started, if there is one.</param>
/// <param name="EarlierDays">Earlier days with play.</param>
/// <param name="DaysNeeded">How many days with play it takes in all before anything can be compared.</param>
/// <param name="OnlyThisLeague">Whether the earlier play is only from the chosen league start on.</param>
/// <param name="StandsOut">The one measure worth a look, or unknown when none stands out.</param>
/// <param name="Measures">Every measure.</param>
/// <param name="Records">What is behind the one that stands out, newest first.</param>
[ReadModel]
public record LookBack(
    string Id, DateTimeOffset RecentFrom, int RecentDays, DateTimeOffset? EarlierFrom, int EarlierDays, int DaysNeeded, bool OnlyThisLeague, PlayMeasure StandsOut, MeasuredPlay[] Measures, PlayRecord[] Records)
{
    // The usual range is the middle 80 percent of the earlier stretches.
    const double Low = 0.1;
    const double High = 0.9;

    /// <summary>Compares recent play with earlier play. The log never names a league, so its start is the day the player chose.</summary>
    /// <param name="recentSince">Where recent play begins, as Unix seconds, or 0 for the last 6 to 14 days with play, by how much there is.</param>
    /// <param name="leagueStart">When the player's league began, as Unix seconds, or 0 when not chosen.</param>
    /// <param name="models">The read models.</param>
    /// <returns>The comparison, or nothing without play, again after every change.</returns>
    public static ISubject<IEnumerable<LookBack>> RecentAgainstUsual(long recentSince, long leagueStart, IReadModels models) =>
        Timeline.Observe(models).CombineLatest(models.Observe<TimeMark>(), (visits, marks) => Build(visits, marks, Day(recentSince), Day(leagueStart))).AsLiveQuery();

    internal static IEnumerable<LookBack> Build(Visit[] visits, IEnumerable<TimeMark> marks, DateOnly? recentSince, DateOnly? leagueStart)
    {
        var all = PlayedSession.Build(visits, marks);
        PlayedSession[] league = [.. all.Where(session => leagueStart is null || session.Day >= leagueStart)];
        PlayedSession[] recent = recentSince is null ? PlayedSession.LatestDays(league, MeasureRule.RecentDaysOutOf(PlayedSession.DaysIn(league))) : [.. all.Where(session => session.Day >= recentSince)];
        if (recent.Length == 0)
            return [];

        PlayedSession[] earlier = [.. league.Where(session => session.Day < recent[0].Day)];
        var onlyThisLeague = leagueStart is not null && Stretches(earlier).Length >= MeasureRule.LeastStretches;
        if (!onlyThisLeague)
            earlier = [.. all.Where(session => session.Day < recent[0].Day)];

        var stretches = Stretches(earlier);
        var usualTimes = PlayedSession.UsualMapTimes(earlier);
        // Only maps on both sides, so that maps no longer run do not shape the range either.
        var recentMaps = recent.SelectMany(session => session.Runs).Select(run => run.AreaCode).ToHashSet(StringComparer.Ordinal);
        usualTimes = usualTimes.Where(map => recentMaps.Contains(map.Key)).ToDictionary(map => map.Key, map => map.Value);

        MeasuredPlay[] measures = [.. MeasureRule.All.Select(rule => Weigh(rule, recent, stretches, usualTimes))];
        var standsOut = Choose(measures);
        return [new(
            recent[0].Day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), recent[0].StartedAt, PlayedSession.DaysIn(recent),
            earlier.Length > 0 ? earlier[0].StartedAt : null, PlayedSession.DaysIn(earlier), MeasureRule.LeastDays, onlyThisLeague, standsOut, measures,
            [.. Behind(standsOut, recent, usualTimes).OrderByDescending(record => record.At)])];
    }

    static MeasuredPlay Weigh(MeasureRule rule, PlayedSession[] recent, PlayedSession[][] stretches, Dictionary<string, int> usualTimes)
    {
        var now = rule.Read(recent, usualTimes);
        Sample[] usual = [.. stretches.Select(stretch => rule.Read(stretch, usualTimes)).Where(sample => sample.Amount >= rule.LeastInStretch)];
        var hasRange = usual.Length >= MeasureRule.LeastStretches;
        double? low = hasRange ? MeasureRule.Quantile(usual.Select(sample => sample.Value), Low) : null;
        double? high = hasRange ? MeasureRule.Quantile(usual.Select(sample => sample.Value), High) : null;
        var enough = hasRange && PlayedSession.DaysIn(recent) >= MeasureRule.LeastRecentDays && now.Amount >= rule.LeastAmount
            && now.Deaths + usual.Sum(sample => sample.Deaths) >= rule.LeastDeaths;
        var difference = !enough ? Difference.Unknown : now.Value > high ? Difference.More : now.Value < low ? Difference.Less : Difference.WithinUsual;
        return new(
            rule.Measure, rule.Title, rule.Definition, rule.Question, rule.CountedIn, rule.Needs, now.Amount > 0 ? now.Value : null, now.Amount,
            low, high, usual.Sum(sample => sample.Amount), usual.Length, difference);
    }

    // The one furthest outside, measured in widths of its own range, so that measures with different units can be held side by side.
    static PlayMeasure Choose(MeasuredPlay[] measures) => measures.Where(measure => measure.Difference is Difference.More or Difference.Less)
        .MaxBy(measure => (measure.Difference == Difference.More ? measure.Recent - measure.UsualHigh : measure.UsualLow - measure.Recent) / Math.Max(1e-6, measure.UsualHigh!.Value - measure.UsualLow!.Value))
        ?.Measure ?? PlayMeasure.Unknown;

    // Counted back from the recent side; days left over at the far end make no stretch.
    static PlayedSession[][] Stretches(PlayedSession[] earlier) =>
        [.. earlier.GroupBy(session => session.Day).OrderByDescending(day => day.Key).Chunk(MeasureRule.StretchDays)
            .Where(days => days.Length == MeasureRule.StretchDays).Select(days => days.SelectMany(day => day).ToArray())];

    static IEnumerable<PlayRecord> Behind(PlayMeasure measure, PlayedSession[] recent, Dictionary<string, int> usualTimes) => measure switch
    {
        PlayMeasure.DeathsPerHour or PlayMeasure.TownShare => recent.Select(session => new PlayRecord(
            session.Id, session.StartedAt, string.Empty, Seconds(session.Visits), Seconds(session.Visits.Where(MeasureRule.IsTown)), 0, session.Visits.Sum(visit => visit.Deaths.Length), false)),
        PlayMeasure.MapTime => recent.SelectMany(session => session.Runs.Where(run => usualTimes.ContainsKey(run.AreaCode))
            .Select(run => new PlayRecord(session.Id, run.StartedAt, run.AreaName, run.Seconds, 0, usualTimes[run.AreaCode], 0, false))),
        PlayMeasure.LateDeaths => recent.SelectMany(session => MeasureRule.InLongSession(session)
            .Select(death => new PlayRecord(session.Id, death.At, death.Visit.Area.Name, 0, 0, 0, 1, death.Late))),
        _ => []
    };

    static int Seconds(IEnumerable<Visit> visits) => (int)visits.Sum(visit => visit.Duration.TotalSeconds);

    static DateOnly? Day(long seconds) => seconds <= 0 ? null : DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeSeconds(seconds).LocalDateTime);
}
