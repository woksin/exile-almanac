using System.Globalization;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Markers.Listing;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Vault.Worth.Listing;

namespace ExileAlmanac.Recap.ThenAndNow;

/// <summary>What kind of start it is.</summary>
public enum StartKind
{
    /// <summary>A day the player typed or marked as a league start.</summary>
    League,

    /// <summary>The first time a character was seen.</summary>
    Character
}

/// <summary>A start that can be chosen.</summary>
/// <param name="Id">Identifies it.</param>
/// <param name="Kind">League or character.</param>
/// <param name="Name">The character, or the player's own words for a marked league day, or empty for a typed one.</param>
/// <param name="StartedAt">When it began.</param>
public record StartChoice(string Id, StartKind Kind, string Name, DateTimeOffset StartedAt);

/// <summary>What a line counts.</summary>
public enum StartMeasure
{
    Level,
    Maps,
    Deaths,

    /// <summary>0 until the campaign was finished, then 1.</summary>
    Campaign,

    /// <summary>The vault in Divine Orbs at the prices of the count.</summary>
    Worth
}

/// <summary>A value from a point on the clock until the next one.</summary>
/// <param name="At">Hours played or days since the start.</param>
/// <param name="Value">The value.</param>
public record ClockPoint(double At, double Value);

/// <summary>One number over the clock of one start.</summary>
/// <param name="Measure">What it counts.</param>
/// <param name="Points">Where it changed, thinned; empty when nothing was recorded.</param>
/// <param name="AtNow">The value at the point both starts have reached, or null when not recorded by then.</param>
public record StartLine(StartMeasure Measure, ClockPoint[] Points, double? AtNow);

/// <summary>One of the two starts.</summary>
/// <param name="Start">Which.</param>
/// <param name="Length">How far its clock has run: hours played, or days until last seen.</param>
/// <param name="PlayedSeconds">Time played.</param>
/// <param name="Lines">One for each measure.</param>
public record StartSide(StartChoice Start, double Length, int PlayedSeconds, StartLine[] Lines);

/// <summary>Two of the player's own starts at the same number of hours or days in.</summary>
/// <param name="Id">The clock used.</param>
/// <param name="Choices">Every start, leagues first, the latest first.</param>
/// <param name="Now">The shorter of the two lengths, or 0 when either has no play.</param>
/// <param name="Sides">The chosen starts, two unless there are fewer to choose from.</param>
[ReadModel]
public record TwoStarts(string Id, StartChoice[] Choices, double Now, StartSide[] Sides)
{
    internal const string Days = "days";

    const int MostPoints = 100;

    /// <summary>Two starts side by side; empty when there is nothing to start from.</summary>
    /// <param name="first">A start, or "default" for the latest league, else the latest character.</param>
    /// <param name="second">A start, or "default" for the league or character before.</param>
    /// <param name="clock">"days" for days since the start; anything else is hours played.</param>
    /// <param name="leagueStart">The day the player typed as their league start, as Unix seconds, or 0.</param>
    /// <param name="models">The read models.</param>
    /// <returns>At most one, again after every change.</returns>
    public static ISubject<IEnumerable<TwoStarts>> SideBySide(string first, string second, string clock, long leagueStart, IReadModels models) =>
        Timeline.Observe(models).CombineLatest(
            models.Observe<DayMark>(), models.Observe<VaultLedger>(),
            (visits, marks, ledgers) => Build(first, second, clock, leagueStart, visits, marks, ledgers)).AsLiveQuery();

    internal static IEnumerable<TwoStarts> Build(
        string first, string second, string clock, long leagueStart, Visit[] visits, IEnumerable<DayMark> marks, IEnumerable<VaultLedger> ledgers)
    {
        var leagues = LeaguesOf(marks, leagueStart);
        StartChoice[] characters = [.. visits.Where(visit => visit.Character.Length > 0).GroupBy(visit => visit.Character)
            .Select(character => new StartChoice($"character:{character.Key}", StartKind.Character, character.Key, character.Min(visit => visit.EnteredAt)))
            .OrderByDescending(character => character.StartedAt)];
        StartChoice[] choices = [.. leagues, .. characters];
        if (choices.Length == 0)
            return [];

        var usual = leagues.Length > 1 ? leagues : characters.Length > 1 ? characters : choices;
        var one = Array.Find(choices, choice => choice.Id == first) ?? usual[0];
        var other = Array.Find(choices, choice => choice.Id == second) ?? usual.FirstOrDefault(choice => choice.Id != one.Id);
        var days = clock == Days;
        VaultLedger[] vaults = [.. ledgers];
        Recorded[] sides = [.. new[] { one, other }.OfType<StartChoice>().Select(start => Record(start, VisitsOf(start, leagues, visits), vaults, days))];
        var now = sides.Length == 2 ? sides.Min(side => side.Length) : 0;
        return [new(days ? Days : "hours", choices, now, [.. sides.Select(side => SideAt(side, now))])];
    }

    // Only the player's own words make a league start: a day they typed, or a mark that says league.
    static StartChoice[] LeaguesOf(IEnumerable<DayMark> marks, long typed)
    {
        var days = marks.Where(mark => mark.What.Contains("league", StringComparison.OrdinalIgnoreCase))
            .Select(mark => (Day: DateOnly.ParseExact(mark.Day, "yyyy-MM-dd", CultureInfo.InvariantCulture), mark.What));
        if (typed > 0)
            days = days.Append((DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeSeconds(typed).LocalDateTime), string.Empty));

        return [.. days.GroupBy(day => day.Day).OrderByDescending(day => day.Key).Select(day => new StartChoice(
            $"league:{day.Key.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}", StartKind.League,
            day.Select(mark => mark.What).Where(what => what.Length > 0).Order(StringComparer.Ordinal).FirstOrDefault() ?? string.Empty,
            new DateTimeOffset(day.Key.ToDateTime(TimeOnly.MinValue, DateTimeKind.Local))))];
    }

    // A league ends where the next one the player knows of begins.
    static Visit[] VisitsOf(StartChoice start, StartChoice[] leagues, Visit[] visits)
    {
        if (start.Kind == StartKind.Character)
            return [.. visits.Where(visit => visit.Character == start.Name)];

        var end = leagues.Where(league => league.StartedAt > start.StartedAt).Select(league => league.StartedAt).DefaultIfEmpty(DateTimeOffset.MaxValue).Min();
        return [.. visits.Where(visit => visit.EnteredAt >= start.StartedAt && visit.EnteredAt < end)];
    }

    static Recorded Record(StartChoice start, Visit[] visits, VaultLedger[] ledgers, bool days)
    {
        var played = TimeSpan.Zero;
        var before = visits.Select(visit =>
        {
            var sofar = played;
            played += visit.Duration;
            return (Visit: visit, Played: sofar);
        }).ToArray();

        // Where a moment lies on the chosen clock. Time between visits does not move the played clock.
        double At(DateTimeOffset moment)
        {
            if (days)
                return (moment - start.StartedAt).TotalDays;

            var (visit, sofar) = before.LastOrDefault(stay => stay.Visit.EnteredAt <= moment);
            return visit is null ? 0 : (sofar + TimeSpan.FromTicks(Math.Min((moment - visit.EnteredAt).Ticks, visit.Duration.Ticks))).TotalHours;
        }

        var length = visits.Length == 0 ? 0 : days ? At(visits.Max(visit => visit.LeftAt)) : played.TotalHours;
        return new(start, length, (int)played.TotalSeconds,
        [
            (StartMeasure.Level, LevelsOf(visits, At)),
            (StartMeasure.Maps, CountOf(visits, visits.Where(visit => visit.Area.Kind == AreaKind.Map).DistinctBy(visit => (visit.Area.Code, visit.Instance)).Select(visit => At(visit.EnteredAt)))),
            (StartMeasure.Deaths, CountOf(visits, visits.SelectMany(visit => visit.Deaths).Select(At))),
            (StartMeasure.Campaign, CampaignOf(visits, At)),
            (StartMeasure.Worth, WorthOf(visits, ledgers, At))
        ]);
    }

    static ClockPoint[] LevelsOf(Visit[] visits, Func<DateTimeOffset, double> at)
    {
        var top = 0;
        return [.. visits.SelectMany(visit => visit.Levels).OrderBy(level => level.At).Where(level => level.Level > top)
            .Select(level => new ClockPoint(at(level.At), top = level.Level))];
    }

    static ClockPoint[] CountOf(Visit[] visits, IEnumerable<double> moments) =>
        visits.Length == 0 ? [] : [new(0, 0), .. moments.Order().Select((moment, index) => new ClockPoint(moment, index + 1))];

    // Finished means a character that was seen in the campaign opened a map. A log that never shows the campaign says nothing.
    static ClockPoint[] CampaignOf(Visit[] visits, Func<DateTimeOffset, double> at)
    {
        var campaigning = new HashSet<string>(StringComparer.Ordinal);
        foreach (var visit in visits)
        {
            if (visit.Area.Kind == AreaKind.Campaign)
                campaigning.Add(visit.Character);
            else if (visit.Area.Kind == AreaKind.Map && campaigning.Contains(visit.Character))
                return [new(0, 0), new(at(visit.EnteredAt), 1)];
        }
        return campaigning.Count == 0 ? [] : [new(0, 0)];
    }

    // Counts of different leagues are never mixed: the vault counted most during this stretch is the one shown.
    static ClockPoint[] WorthOf(Visit[] visits, VaultLedger[] ledgers, Func<DateTimeOffset, double> at)
    {
        if (visits.Length == 0)
            return [];

        var from = visits[0].EnteredAt;
        var to = visits.Max(visit => visit.LeftAt);
        var counts = ledgers.Select(ledger => ledger.Counts.Where(count => count.At >= from && count.At <= to).ToArray())
            .OrderByDescending(found => found.Length).FirstOrDefault() ?? [];
        return [.. counts.OrderBy(count => count.At).Select(count => new ClockPoint(at(count.At), count.Items.Sum(item => item.Count * item.DivineEach)))];
    }

    static StartSide SideAt(Recorded side, double now) => new(
        side.Start, side.Length, side.PlayedSeconds,
        [.. side.Lines.Select(line => new StartLine(
            line.Measure, Thinned(line.Points, side.Length), now > 0 ? line.Points.LastOrDefault(point => point.At <= now)?.Value : null))]);

    // The last change in each slice of the clock is kept, and the line is carried to where the start's clock stands.
    static ClockPoint[] Thinned(ClockPoint[] points, double length)
    {
        if (points.Length == 0)
            return [];

        ClockPoint[] kept = points.Length <= MostPoints || length <= 0
            ? points
            : [points[0], .. points.Skip(1).GroupBy(point => (int)(point.At / length * MostPoints)).Select(slice => slice.Last())];
        return kept[^1].At < length ? [.. kept, new(length, kept[^1].Value)] : kept;
    }

    sealed record Recorded(StartChoice Start, double Length, int PlayedSeconds, (StartMeasure Measure, ClockPoint[] Points)[] Lines);
}
