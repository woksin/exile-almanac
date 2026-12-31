using ExileAlmanac.Journal.Markers.Listing;

namespace ExileAlmanac.Specs.Journal.Markers.Listing.for_LeagueStarts;

public class when_reading_the_first_prices : Specification
{
    static readonly DateTimeOffset _readAt = new(2025, 6, 30, 12, 0, 0, TimeSpan.Zero);
    Marker[] _starts = [];

    void Because() => _starts =
    [
        .. LeagueStarts.From(
            [
                new("new/currency", "New", _readAt.AddDays(-10), _readAt),
                new("new/runes", "New", _readAt.AddDays(-9), _readAt),
                new("old/currency", "Old", _readAt.AddDays(-29), _readAt),
                new("old/runes", "Old", _readAt.AddDays(-2), _readAt)
            ],
            TimeZoneInfo.Utc)
    ];

    [Fact] void should_only_see_the_league_that_was_silent_before() => _starts.Select(start => start.What).ShouldContainOnly("New league started");
    [Fact] void should_take_the_day_of_the_first_trade() => _starts[0].Day.ShouldEqual("2025-06-20");
    [Fact] void should_not_be_a_mark_to_withdraw() => _starts[0].Marked.ShouldBeFalse();
}
