using System.Globalization;
using Cratis.Arc.Chronicle.ReadModels;
using ExileAlmanac.Journal.Markers.Marking;
using ExileAlmanac.Journal.Markers.Withdrawing;
using ExileAlmanac.Market.Prices.Collecting;

namespace ExileAlmanac.Journal.Markers.Listing;

/// <summary>A mark the player made and has not withdrawn.</summary>
/// <param name="Id">The mark.</param>
/// <param name="Day">The day, as yyyy-MM-dd.</param>
/// <param name="What">What happened.</param>
[ReadModel]
public record DayMark(string Id, string Day, string What)
{
    public static DayMark Reduce(DayMarked marked, DayMark? current, EventContext context) => new(context.EventSourceId.Value, marked.Day, marked.What);

    public static DayMark? Reduce(DayMarkWithdrawn withdrawn, DayMark? current) => null;
}

/// <summary>The first prices of one category of a league, and when the almanac came to read them.</summary>
/// <param name="Id">The league and category.</param>
/// <param name="League">The league.</param>
/// <param name="FirstTradedAt">The earliest hour that had a price.</param>
/// <param name="ReadAt">When the almanac recorded that hour.</param>
[ReadModel]
public record FirstPrices(string Id, string League, DateTimeOffset FirstTradedAt, DateTimeOffset ReadAt)
{
    public static FirstPrices Reduce(PricesMoved moved, FirstPrices? current, EventContext context) =>
        current is not null && current.FirstTradedAt <= moved.MovedAt ? current : new(context.EventSourceId.Value, moved.League, moved.MovedAt, context.Occurred);
}

/// <summary>Something that happened on a day, shown beside the numbers over time.</summary>
/// <param name="Id">Identifies the marker.</param>
/// <param name="Day">The day, as yyyy-MM-dd.</param>
/// <param name="What">The words.</param>
/// <param name="Marked">Whether the player made it, and so can withdraw it.</param>
[ReadModel]
public record Marker(string Id, string Day, string What, bool Marked)
{
    /// <summary>The player's marks and the league starts, the oldest first.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>The markers, again after every change.</returns>
    public static ISubject<IEnumerable<Marker>> AllMarkers(IReadModels models) =>
        models.Observe<DayMark>().CombineLatest(models.Observe<FirstPrices>(), (marks, prices) => All(marks, prices, TimeZoneInfo.Local)).AsLiveQuery();

    internal static IEnumerable<Marker> All(IEnumerable<DayMark> marks, IEnumerable<FirstPrices> prices, TimeZoneInfo zone) =>
        [.. marks.Select(mark => new Marker(mark.Id, mark.Day, mark.What, true))
            .Concat(LeagueStarts.From(prices, zone))
            .OrderBy(marker => marker.Day, StringComparer.Ordinal).ThenBy(marker => marker.What, StringComparer.Ordinal)];
}

/// <summary>
/// Works out when a league started from the prices. A new almanac looks a month back, one hour a day, and a league that
/// had no trade on the first days it looked at, but has later, started in between. A league that traded from the first
/// day looked at may be any age, so nothing is said about it. It is a reading of the trade, not an announced date.
/// </summary>
public static class LeagueStarts
{
    /// <summary>How long without any trade, before the first price, makes it a start.</summary>
    public static readonly TimeSpan SilenceNeeded = TimeSpan.FromDays(3);

    /// <summary>The league starts the prices show.</summary>
    /// <param name="prices">The first prices of every category followed.</param>
    /// <param name="zone">The time zone of the player, for the day.</param>
    /// <returns>One marker for each league whose start was seen.</returns>
    public static IEnumerable<Marker> From(IEnumerable<FirstPrices> prices, TimeZoneInfo zone) =>
        prices.GroupBy(price => price.League, StringComparer.Ordinal)
            .Select(league => league.MinBy(price => price.FirstTradedAt)!)
            .Where(first => first.FirstTradedAt - first.ReadAt.AddDays(1 - PriceCollector.DaysBack) >= SilenceNeeded)
            .Select(first => new Marker(
                $"league:{first.League}", TimeZoneInfo.ConvertTime(first.FirstTradedAt, zone).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                $"{first.League} league started", false));
}
