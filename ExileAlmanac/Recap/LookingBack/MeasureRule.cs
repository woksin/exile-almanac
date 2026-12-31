using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Deaths.Patterns;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Recap.LookingBack;

/// <summary>A number read from some play.</summary>
/// <param name="Value">The number.</param>
/// <param name="Amount">How much it was counted from.</param>
/// <param name="Deaths">Deaths behind it, where it counts deaths.</param>
internal readonly record struct Sample(double Value, double Amount, int Deaths = 0);

/// <summary>How one measure is worked out, and how much play it needs. The amounts are the almanac's own choice, not a rule of the game.</summary>
/// <param name="Measure">The measure.</param>
/// <param name="Title">Its name.</param>
/// <param name="Definition">What it is, in one sentence.</param>
/// <param name="Question">What the player is asked when it stands out.</param>
/// <param name="CountedIn">What its amounts are.</param>
/// <param name="LeastAmount">The least amount on the recent side, so one odd evening does not decide.</param>
/// <param name="LeastInStretch">The least amount for a stretch of earlier play to count towards the usual range.</param>
/// <param name="LeastDeaths">The fewest deaths on both sides together.</param>
/// <param name="Read">Works out the number, given the usual time in each map.</param>
internal sealed record MeasureRule(
    PlayMeasure Measure, string Title, string Definition, string Question, string CountedIn, double LeastAmount, double LeastInStretch, int LeastDeaths,
    Func<PlayedSession[], Dictionary<string, int>, Sample> Read)
{
    /// <summary>Recent play is at most this many days with play, unless the player chooses a date.</summary>
    internal const int RecentDays = 14;

    /// <summary>Two stretches: a single good or bad evening should not be able to stand out.</summary>
    internal const int LeastRecentDays = 6;

    /// <summary>Earlier play is cut into stretches of this many days with play. Shorter than the recent side, so the range errs on the wide side.</summary>
    internal const int StretchDays = 3;

    /// <summary>With fewer stretches than this, a range would be little more than two of them.</summary>
    internal const int LeastStretches = 6;

    /// <summary>How many days with play it takes before anything can be compared.</summary>
    internal const int LeastDays = LeastRecentDays + (LeastStretches * StretchDays);

    /// <summary>Early on, recent play is a shorter piece, so that enough is left to compare it with.</summary>
    internal static int RecentDaysOutOf(int days) => Math.Clamp(days - (LeastStretches * StretchDays), LeastRecentDays, RecentDays);

    /// <summary>A long session, for deaths late in one.</summary>
    internal static readonly TimeSpan LongSession = TimeSpan.FromHours(2);

    internal static readonly MeasureRule[] All =
    [
        new(PlayMeasure.DeathsPerHour, "Deaths per hour", "Deaths for each hour in areas, with town and hideout left out.",
            "What was different about these sessions?", "hours in areas", 5, 1, DeathPattern.FewestDeaths, DeathsPerHour),
        new(PlayMeasure.MapTime, "Time in a map", "The middle map run against your own earlier middle time in the same map, where 100% is the same; only finished runs without a death, in maps you ran both recently and at least 3 times earlier.",
            "What has changed in how you run these maps?", "map runs", 10, 3, 0, MapTime),
        new(PlayMeasure.TownShare, "Time in town and hideout", "The share of session time spent in town and hideout, also when you were away from the keyboard.",
            "What did you spend this time on?", "hours played", 5, 1, 0, TownShare),
        new(PlayMeasure.LateDeaths, "Deaths late in long sessions", "The share of deaths that came in the last third, among sessions of 2 hours or more.",
            "What do you remember about how these sessions ended?", "deaths in long sessions", 10, 3, 0, LateDeaths)
    ];

    /// <summary>What a measure needs before anything is said about it.</summary>
    internal string Needs => $"{NeedsForOneSide}, and {LeastStretches} earlier stretches of {StretchDays} days with at least {LeastInStretch:0} {CountedIn} each{(LeastDeaths > 0 ? $", and {LeastDeaths} deaths in all" : string.Empty)}";

    /// <summary>What one side needs before its number is shown.</summary>
    internal string NeedsForOneSide => $"{LeastRecentDays} days with play and {LeastAmount:0} {CountedIn}";

    internal static MeasureRule For(PlayMeasure measure) => All.First(rule => rule.Measure == measure);

    /// <summary>The value below which a share of the values lie, read between the two nearest.</summary>
    internal static double Quantile(IEnumerable<double> values, double share)
    {
        double[] sorted = [.. values.Order()];
        var place = share * (sorted.Length - 1);
        var below = (int)place;
        return below + 1 < sorted.Length ? sorted[below] + ((place - below) * (sorted[below + 1] - sorted[below])) : sorted[below];
    }

    /// <summary>The deaths of a long session with whether each came in the last third, or nothing when it was short.</summary>
    internal static IEnumerable<(Visit Visit, DateTimeOffset At, bool Late)> InLongSession(PlayedSession session)
    {
        // A game left running overnight would move the last third to the night, so a session ends with the last thing the log said.
        var last = session.Visits[^1];
        var length = last.Deaths.Concat(last.Levels.Select(level => level.At)).Append(last.EnteredAt).Max() - session.StartedAt;
        return length < LongSession ? [] : session.Visits.SelectMany(visit => visit.Deaths.Select(at => (visit, at, at - session.StartedAt >= length * 2 / 3)));
    }

    static Sample DeathsPerHour(PlayedSession[] sessions, Dictionary<string, int> usualTimes)
    {
        var (deaths, hours) = DeathPattern.InDanger(sessions.SelectMany(session => session.Visits));
        return new(hours > 0 ? deaths / hours : 0, hours, deaths);
    }

    // Each run is held against its own map, so a new mix of long and short maps does not look like a new pace.
    static Sample MapTime(PlayedSession[] sessions, Dictionary<string, int> usualTimes)
    {
        double[] against = [.. sessions.SelectMany(session => session.Runs).Where(run => usualTimes.ContainsKey(run.AreaCode)).Select(run => (double)run.Seconds / usualTimes[run.AreaCode])];
        return new(against.Length > 0 ? Quantile(against, 0.5) : 0, against.Length);
    }

    static Sample TownShare(PlayedSession[] sessions, Dictionary<string, int> usualTimes)
    {
        var hours = Hours(sessions.SelectMany(session => session.Visits));
        return new(hours > 0 ? Hours(sessions.SelectMany(session => session.Visits).Where(IsTown)) / hours : 0, hours);
    }

    static Sample LateDeaths(PlayedSession[] sessions, Dictionary<string, int> usualTimes)
    {
        bool[] late = [.. sessions.SelectMany(InLongSession).Select(death => death.Late)];
        return new(late.Length > 0 ? (double)late.Count(isLate => isLate) / late.Length : 0, late.Length);
    }

    internal static bool IsTown(Visit visit) => visit.Area.Kind is AreaKind.Town or AreaKind.Hideout;

    static double Hours(IEnumerable<Visit> visits) => visits.Sum(visit => visit.Duration.TotalHours);
}
