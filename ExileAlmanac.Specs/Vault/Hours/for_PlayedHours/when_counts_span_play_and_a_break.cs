using ExileAlmanac.Journal.Sessions.Recording;
using ExileAlmanac.Vault.Hours.Reading;

namespace ExileAlmanac.Specs.Vault.Hours.for_PlayedHours;

public class when_counts_span_play_and_a_break : almanac_with_counts
{
    void Establish()
    {
        Claim(Exile);
        CountIn(League, Count(0, 10), Count(2, 16), Count(4, 16, 2), Count(6, 16, 3));
        Play(_at.AddHours(-1), _at.AddHours(1.5),
            new(PlayEntryKind.Area, _at.AddHours(-1), "HideoutSummit"), new(PlayEntryKind.Death, _at.AddHours(-0.5), Exile),
            new(PlayEntryKind.Area, _at.AddHours(0.5), "MapRiverside", Instance: 1),
            new(PlayEntryKind.Area, _at.AddHours(0.75), "HideoutSummit"),
            new(PlayEntryKind.Area, _at.AddHours(1), "MapRiverside", Instance: 1));
        Map(4, Exile);
    }

    Task Because() => ReadHours();

    CountStretch[] Stretches => _reports.Single().Stretches;

    [Fact] void should_show_the_newest_counts_first() => Stretches.Select(stretch => stretch.To).ShouldEqual([_at.AddHours(6), _at.AddHours(4), _at.AddHours(2)]);

    [Fact] void should_clip_the_play_and_count_a_return_as_the_same_map() =>
        Rates(Stretches[^1]).ShouldEqual((1.5, 1, 4d, 6d));

    [Fact] void should_have_no_rate_when_there_was_no_play() =>
        Rates(Stretches[1]).ShouldEqual((0d, 0, null, null));

    [Fact] void should_leave_prices_out_of_both_rates()
    {
        var stretch = Stretches[0];
        (stretch.FromPrices, stretch.FromItems, stretch.PerHour, stretch.PerMap).ShouldEqual((16d, 0d, 0d, 0d));
    }

    static (double?, int?, double?, double?) Rates(CountStretch stretch) => (stretch.Hours, stretch.Maps, stretch.PerHour, stretch.PerMap);
}
