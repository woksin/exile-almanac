using ExileAlmanac.Journal.Areas;

namespace ExileAlmanac.Journal.Sessions.Ribbons;

/// <summary>A stretch of play in one kind of place.</summary>
/// <param name="Kind">The kind of place.</param>
/// <param name="From">Seconds after the session started.</param>
/// <param name="Seconds">How long it lasted.</param>
public record RibbonStretch(AreaKind Kind, int From, int Seconds);

/// <summary>A session reduced to what a chart of many days needs.</summary>
/// <param name="Id">The session.</param>
/// <param name="StartedAt">When it started.</param>
/// <param name="EndedAt">When it ended, or the last thing known about it.</param>
/// <param name="Character">The character played most.</param>
/// <param name="Stretches">What kind of place, when. Neighbouring stays in the same kind are one stretch.</param>
/// <param name="Deaths">Seconds after the start of each death.</param>
/// <param name="Levels">Seconds after the start of each level gained.</param>
[ReadModel]
public record PlayRibbon(
    Guid Id, DateTimeOffset StartedAt, DateTimeOffset EndedAt, string Character, RibbonStretch[] Stretches, int[] Deaths, int[] Levels)
{
    /// <summary>The ribbons of the most recent sessions, newest first.</summary>
    /// <param name="sessions">How many sessions at most.</param>
    /// <param name="models">The read models.</param>
    /// <returns>The ribbons, again after every change.</returns>
    public static ISubject<IEnumerable<PlayRibbon>> RecentRibbons(int sessions, IReadModels models) =>
        Timeline.Observe(models).Select(visits => Draw(visits, sessions)).AsLiveQuery();

    internal static IEnumerable<PlayRibbon> Draw(Visit[] visits, int sessions) =>
        [.. visits.GroupBy(visit => visit.SessionId.Value).OrderByDescending(session => session.First().EnteredAt)
            .Take(Math.Clamp(sessions, 1, 500)).Select(session => Draw(session.Key, [.. session]))];

    static PlayRibbon Draw(Guid id, Visit[] visits)
    {
        var start = visits[0].EnteredAt;
        var stretches = new List<RibbonStretch>();
        foreach (var visit in visits)
        {
            if (stretches.Count > 0 && stretches[^1].Kind == visit.Area.Kind)
                stretches[^1] = stretches[^1] with { Seconds = Since(visit.LeftAt) - stretches[^1].From };
            else
                stretches.Add(new(visit.Area.Kind, Since(visit.EnteredAt), (int)visit.Duration.TotalSeconds));
        }

        return new(
            id, start, visits[^1].LeftAt, visits.GroupBy(visit => visit.Character).MaxBy(group => group.Sum(visit => visit.Duration.TotalSeconds))!.Key,
            [.. stretches], [.. visits.SelectMany(visit => visit.Deaths).Select(Since)], [.. visits.SelectMany(visit => visit.Levels).Select(level => Since(level.At))]);

        int Since(DateTimeOffset at) => (int)(at - start).TotalSeconds;
    }
}
