using ExileAlmanac.Recap.Story;
using static ExileAlmanac.Specs.Recap.Play;

namespace ExileAlmanac.Specs.Recap.Story.for_LeagueStory;

public class when_a_league_was_played_for_days : Specification
{
    LeagueStory _story = null!;

    void Because() => _story = LeagueStory.Build(
        "League", DateTimeOffset.UnixEpoch,
        [
            Stay(Town, Noon(1), 30), Stay(Coast, Noon(1).AddMinutes(30), 60, session: Noon(1)),
            Stay(Map, Noon(2), 90, [10, 20, 60]),
            Stay(OtherMap, Noon(3), 180, [30])
        ],
        [], [], [], []).Single();

    [Fact] void should_add_up_the_time() => (_story.Seconds, _story.TownSeconds).ShouldEqual((6 * 3600, 1800));
    [Fact] void should_count_what_was_played() => (_story.Sessions, _story.Maps, _story.Areas, _story.Deaths).ShouldEqual((3, 2, 4, 4));
    [Fact] void should_begin_and_end_outside_town() => (_story.First!.Name, _story.Last!.Name).ShouldEqual(("The Coast", "Other Map"));
    [Fact] void should_find_where_most_time_went() => (_story.Favourite!.Name, _story.Favourite.Seconds).ShouldEqual(("Other Map", 3 * 3600));
    [Fact] void should_find_the_deadliest_place() => (_story.Deadliest!.Name, _story.Deadliest.Deaths, _story.Deadliest.SecondsIn).ShouldEqual(("Test Map", 3, 20 * 60));
    [Fact] void should_say_that_the_deadliest_place_was_left_alone() => _story.Deadliest!.ReturnedAfter.ShouldBeFalse();
    [Fact] void should_take_the_day_without_deaths_as_the_best() => _story.BestDay!.Day.ShouldEqual(new DateTimeOffset(Noon(1).LocalDateTime.Date));
    [Fact] void should_take_the_day_with_most_deaths_as_the_worst() => _story.WorstDay!.Deaths.ShouldEqual(3);
    [Fact] void should_compare_the_longest_session_to_the_usual_one() => (_story.Longest!.Areas, _story.Longest.UsualSeconds).ShouldEqual((1, 90 * 60));
    [Fact] void should_put_time_in_the_hours_it_was_played() => (_story.Hours[12], _story.Hours[14], _story.Hours.Sum()).ShouldEqual((3 * 3600, 3600, 6 * 3600));
}
