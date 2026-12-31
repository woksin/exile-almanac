using ExileAlmanac.Atlas.Bests.Counting;
using ExileAlmanac.Atlas.Bests.LeavingOut;

namespace ExileAlmanac.Atlas.Bests;

/// <summary>Whether a time counts towards the player's bests, and why not.</summary>
public enum TimeStanding
{
    Unknown = 0,
    Counts = 1,
    Died = 2,
    LeftAtOnce = 3,
    Unfinished = 4,
    CountedByPlayer = 5,
    LeftOutByPlayer = 6
}

/// <summary>What the player last decided about a time.</summary>
/// <param name="Id">The run.</param>
/// <param name="Counted">Whether it counts.</param>
[ReadModel]
public record TimeMark(TimedRunId Id, bool Counted)
{
    public static TimeMark Reduce(RunTimeCounted counted, TimeMark? current, EventContext context) => new(context.EventSourceId.Value, true);

    public static TimeMark Reduce(RunTimeLeftOut leftOut, TimeMark? current, EventContext context) => new(context.EventSourceId.Value, false);
}

/// <summary>The rules for which times are compared.</summary>
internal static class TimeRules
{
    // The log does not say whether an area was finished. Under a minute it was hardly played; that is the almanac's own cut-off.
    const int LeftAtOnceSeconds = 60;

    /// <summary>Decides whether a time counts. The player's own word wins once the run is over.</summary>
    /// <param name="seconds">The time.</param>
    /// <param name="deaths">Deaths during it.</param>
    /// <param name="finished">Whether the player has moved on.</param>
    /// <param name="mark">What the player decided, if anything.</param>
    /// <returns>The standing.</returns>
    internal static TimeStanding Judge(int seconds, int deaths, bool finished, TimeMark? mark) =>
        !finished ? TimeStanding.Unfinished
        : mark is not null ? (mark.Counted ? TimeStanding.CountedByPlayer : TimeStanding.LeftOutByPlayer)
        : deaths > 0 ? TimeStanding.Died
        : seconds < LeftAtOnceSeconds ? TimeStanding.LeftAtOnce : TimeStanding.Counts;

    /// <summary>Whether a time may be a best.</summary>
    /// <param name="standing">Its standing.</param>
    /// <returns><see langword="true"/> when it may.</returns>
    internal static bool MayBeBest(this TimeStanding standing) => standing is TimeStanding.Counts or TimeStanding.CountedByPlayer;

    /// <summary>The middle of some times.</summary>
    /// <param name="times">The times.</param>
    /// <returns>The median, or nothing without times.</returns>
    internal static int? Median(IEnumerable<int> times)
    {
        int[] sorted = [.. times.Order()];
        return sorted.Length == 0 ? null : (sorted[(sorted.Length - 1) / 2] + sorted[sorted.Length / 2]) / 2;
    }
}
