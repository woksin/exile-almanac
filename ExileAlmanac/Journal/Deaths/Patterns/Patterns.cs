using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Journal.Deaths.Patterns;

/// <summary>How a condition's death rate compares with the rest of the time.</summary>
public enum RateDifference
{
    Unknown = 0,
    NotClear = 1,
    MoreOften = 2,
    LessOften = 3
}

/// <summary>Deaths under one condition, against the time played under it.</summary>
/// <param name="Name">The condition.</param>
/// <param name="Deaths">Deaths under it.</param>
/// <param name="Hours">Hours played under it, towns and hideouts aside.</param>
/// <param name="Difference">How it compares with the rest; unknown when too little was played under it.</param>
public record DeathCondition(string Name, int Deaths, double Hours, RateDifference Difference);

/// <summary>One question asked of every death.</summary>
/// <param name="Id">The question.</param>
/// <param name="Title">The question, as a heading.</param>
/// <param name="Deaths">Deaths that can answer it.</param>
/// <param name="EnoughData">Whether there are enough of them to say anything.</param>
/// <param name="Conditions">The rate under each condition.</param>
[ReadModel]
public record DeathPattern(string Id, string Title, int Deaths, bool EnoughData, DeathCondition[] Conditions)
{
    /// <summary>The fewest deaths a pattern is worked out from.</summary>
    internal const int FewestDeaths = 10;

    const int FewestInOneArea = 5;
    const double LeastHours = 0.25;

    // A rate stands out when chance alone would give a gap this large less than once in a hundred.
    const double ByChance = 0.01;

    // Someone away from the keyboard is in no danger. A stay counts for an hour after the last thing the log said there.
    static readonly TimeSpan _attention = TimeSpan.FromHours(1);
    static readonly TimeSpan _step = TimeSpan.FromMinutes(1);

    static readonly Question[] _questions =
    [
        new("session", "Hours into the session", ["First hour", "Second hour", "Third hour", "Fourth hour and later"], moment => Math.Min(3, (int)(moment.At - moment.SessionStart).TotalHours)),
        new("level", "Area level against yours", ["Area 3 or more levels above you", "Within 2 levels", "Area 3 or more levels below you"], LevelGap),
        new("first-minute", "The first minute of an area", ["First minute", "After that"], moment => moment.At - moment.Visit.EnteredAt < TimeSpan.FromMinutes(1) ? 0 : 1),
        new("after-death", "Right after another death", ["Within 10 minutes of a death", "Other times"], moment => moment.At - moment.LastDeath <= TimeSpan.FromMinutes(10) ? 0 : 1),
        new("time", "Time of day", ["Night, 0 to 6", "Morning, 6 to 12", "Afternoon, 12 to 18", "Evening, 18 to 24"], moment => moment.At.ToLocalTime().Hour / 6)
    ];

    /// <summary>Every pattern, also those without enough deaths yet.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>The patterns, again after every change.</returns>
    public static ISubject<IEnumerable<DeathPattern>> PatternsInDeaths(IReadModels models) =>
        Timeline.Observe(models).Select(Build).AsLiveQuery();

    internal static IEnumerable<DeathPattern> Build(Visit[] visits)
    {
        var moments = Moments(visits);
        return [.. _questions.Select(question => Answer(question, moments)), Answer(ByArea(moments), moments, FewestInOneArea)];
    }

    /// <summary>Counts the deaths and the time in danger, by the same rules as the patterns.</summary>
    /// <param name="visits">The visits.</param>
    /// <returns>Deaths, and hours outside towns and hideouts.</returns>
    internal static (int Deaths, double Hours) InDanger(IEnumerable<Visit> visits)
    {
        var moments = Moments(visits);
        return (moments.Count(moment => moment.Died), moments.Sum(moment => moment.Length.TotalHours));
    }

    static Moment[] Moments(IEnumerable<Visit> visits) => [.. visits.GroupBy(visit => visit.SessionId.Value).SelectMany(session => Split([.. session]))];

    static Question ByArea(Moment[] moments)
    {
        string[] repeating = [.. moments.Where(moment => moment.Died).GroupBy(moment => moment.Visit.Area.Name).Where(area => area.Count() >= FewestInOneArea)
            .OrderByDescending(area => area.Count()).ThenBy(area => area.Key, StringComparer.Ordinal).Select(area => area.Key)];
        return new("area", "Areas that keep killing you", [.. repeating, "Everywhere else"], moment => Array.IndexOf(repeating, moment.Visit.Area.Name) is >= 0 and var index ? index : repeating.Length);
    }

    static DeathPattern Answer(Question question, Moment[] moments, int fewestInFirst = 0)
    {
        var conditions = question.Conditions.Select(name => new DeathCondition(name, 0, 0, RateDifference.Unknown)).ToArray();
        foreach (var moment in moments)
        {
            var index = question.Find(moment);
            if (index >= 0)
                conditions[index] = conditions[index] with { Deaths = conditions[index].Deaths + (moment.Died ? 1 : 0), Hours = conditions[index].Hours + moment.Length.TotalHours };
        }
        var deaths = conditions.Sum(condition => condition.Deaths);
        var hours = conditions.Sum(condition => condition.Hours);
        return new(
            question.Id, question.Title, deaths,
            deaths >= FewestDeaths && conditions[0].Deaths >= fewestInFirst && conditions.Count(condition => condition.Hours >= LeastHours) > 1,
            [.. conditions.Where(condition => condition.Hours > 0).Select(condition => condition with { Difference = Compare(condition, deaths, hours) })]);
    }

    static RateDifference Compare(DeathCondition condition, int deaths, double hours)
    {
        if (condition.Hours < LeastHours || hours - condition.Hours < LeastHours)
            return RateDifference.Unknown;

        return Compare(condition.Deaths, deaths, condition.Hours / hours);
    }

    /// <summary>Compares a count with what chance would give. With no difference, each death falls under the condition as often as the player does.</summary>
    /// <param name="under">Deaths under the condition.</param>
    /// <param name="deaths">All deaths.</param>
    /// <param name="share">The share of play under the condition, between 0 and 1.</param>
    /// <returns>The difference.</returns>
    internal static RateDifference Compare(int under, int deaths, double share) =>
        Chance(under, deaths, deaths, share) < ByChance ? RateDifference.MoreOften
        : Chance(0, under, deaths, share) < ByChance ? RateDifference.LessOften : RateDifference.NotClear;

    // The binomial chance of between `from` and `to` deaths out of `total`, in logarithms so that many deaths do not underflow.
    static double Chance(int from, int to, int total, double share)
    {
        var sum = 0d;
        var log = total * Math.Log(1 - share);
        for (var count = 0; count <= to; count++)
        {
            if (count >= from)
                sum += Math.Exp(log);
            log += Math.Log((double)(total - count) / (count + 1) * share / (1 - share));
        }
        return sum;
    }

    static int LevelGap(Moment moment)
    {
        var level = moment.Visit.LevelAt(moment.At);
        if (level == 0 || moment.Visit.AreaLevel == 0)
            return -1;
        return (moment.Visit.AreaLevel - level) switch { >= 3 => 0, > -3 => 1, _ => 2 };
    }

    // Time is counted minute by minute and deaths as moments without length, so both are sorted by the same questions.
    static IEnumerable<Moment> Split(Visit[] session)
    {
        DateTimeOffset[] deaths = [.. session.SelectMany(visit => visit.Deaths)];
        foreach (var visit in session.Where(visit => visit.Area.Kind is not (AreaKind.Town or AreaKind.Hideout)))
        {
            var heard = visit.Deaths.Concat(visit.Levels.Select(level => level.At)).Append(visit.EnteredAt).Max() + _attention;
            var until = heard < visit.LeftAt ? heard : visit.LeftAt;
            for (var at = visit.EnteredAt; at < until; at += _step)
                yield return At(visit, at, until - at < _step ? until - at : _step, false);
            foreach (var at in visit.Deaths)
                yield return At(visit, at, TimeSpan.Zero, true);
        }

        Moment At(Visit visit, DateTimeOffset at, TimeSpan length, bool died)
        {
            var last = Array.FindLastIndex(deaths, death => death < at);
            return new(visit, at, length, died, session[0].EnteredAt, last < 0 ? null : deaths[last]);
        }
    }

    sealed record Moment(Visit Visit, DateTimeOffset At, TimeSpan Length, bool Died, DateTimeOffset SessionStart, DateTimeOffset? LastDeath);

    sealed record Question(string Id, string Title, string[] Conditions, Func<Moment, int> Find);
}
