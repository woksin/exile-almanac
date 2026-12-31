using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Recap.LookingBack;
using ExileAlmanac.Recap.LookingBack.Comparing;

namespace ExileAlmanac.Specs.Recap.LookingBack.Comparing.for_LookBack;

public class when_town_time_is_compared : Specification
{
    LookBack _longer;
    LookBack _shorter;
    LookBack _usual;
    LookBack _fewRecentDays;
    LookBack _fewEarlierDays;
    LookBack _youngLeague;

    void Because()
    {
        _longer = Look(18, 6, 120);
        _shorter = Look(18, 6, 2);
        _usual = Look(18, 6, 35);
        _fewRecentDays = Look(18, 5, 120);
        _fewEarlierDays = Look(17, 6, 120);
        _youngLeague = Look(18, 6, 120, leagueStart: 10);
    }

    [Fact] void should_name_more_time_in_town() => _longer.StandsOut.ShouldEqual(PlayMeasure.TownShare);
    [Fact] void should_call_it_more() => Town(_longer).Difference.ShouldEqual(Difference.More);
    [Fact] void should_list_the_recent_sessions_newest_first() => _longer.Records.Select(record => record.At).ShouldEqual(Enumerable.Range(19, 6).Reverse().Select(Evenings.Day));
    [Fact] void should_name_less_time_as_well() => (_shorter.StandsOut, Town(_shorter).Difference).ShouldEqual((PlayMeasure.TownShare, Difference.Less));
    [Fact] void should_name_nothing_within_the_usual_range() => (_usual.StandsOut, Town(_usual).Difference).ShouldEqual((PlayMeasure.Unknown, Difference.WithinUsual));
    [Fact] void should_list_nothing_when_nothing_stands_out() => _usual.Records.ShouldBeEmpty();
    [Fact] void should_not_judge_too_few_recent_days() => (_fewRecentDays.StandsOut, Town(_fewRecentDays).Difference).ShouldEqual((PlayMeasure.Unknown, Difference.Unknown));
    [Fact] void should_give_no_range_from_too_few_earlier_days() => (_fewEarlierDays.StandsOut, Town(_fewEarlierDays).UsualHigh).ShouldEqual((PlayMeasure.Unknown, null));
    [Fact] void should_use_all_earlier_play_when_the_league_has_too_little() => (_youngLeague.OnlyThisLeague, _youngLeague.EarlierDays).ShouldEqual((false, 18));

    static MeasuredPlay Town(LookBack look) => look.Measures.Single(measure => measure.Measure == PlayMeasure.TownShare);

    // Earlier evenings had between 30 and 40 minutes in town.
    static LookBack Look(int earlier, int recent, int recentTown, int? leagueStart = null)
    {
        Visit[] visits = [.. Evenings.WithTown(1, earlier, day => 30 + ((day - 1) / 3 * 2)), .. Evenings.WithTown(earlier + 1, recent, _ => recentTown)];
        return LookBack.Build(visits, [], Date(earlier + 1), leagueStart is { } start ? Date(start) : null).Single();
    }

    static DateOnly Date(int day) => DateOnly.FromDateTime(Evenings.Day(day).LocalDateTime);
}
