using ExileAlmanac.Recap.Story;
using static ExileAlmanac.Specs.Recap.Play;

namespace ExileAlmanac.Specs.Recap.Story.for_LeagueStory;

public class when_counting_from_a_later_day : Specification
{
    // Level 1 to 4 in ten minutes each before the chosen day; from there, level 6 is the slow one.
    static readonly int[] _minutes = [10, 10, 10, 10, 50, 20, 20, 20, 20];
    LeagueStory _story = null!;

    void Because()
    {
        var at = Noon(1);
        var visits = _minutes.Select((minutes, index) =>
        {
            var stay = Stay(Coast, index < 4 ? at.AddMinutes(10 * index) : at.AddDays(1).AddMinutes(_minutes[4..index].Sum()), minutes, level: index + 1);
            return stay;
        }).ToArray();
        _story = LeagueStory.Build("League", Noon(2).AddHours(-1), visits, [], [], [], []).Single();
    }

    [Fact] void should_leave_out_earlier_play() => _story.Seconds.ShouldEqual(130 * 60);
    [Fact] void should_keep_the_whole_climb_of_the_character() => _story.Climbs.Single().Curve.Length.ShouldEqual(9);
    [Fact] void should_find_the_slowest_level() => (_story.Climbs.Single().SlowestLevel, _story.Climbs.Single().SlowestSeconds).ShouldEqual((6, 50 * 60));
    [Fact] void should_compare_it_to_the_first_levels() => _story.Climbs.Single().AsLongAsLevel.ShouldEqual(5);
}
