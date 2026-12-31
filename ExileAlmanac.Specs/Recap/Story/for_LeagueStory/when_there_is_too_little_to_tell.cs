using ExileAlmanac.Recap.Story;
using static ExileAlmanac.Specs.Recap.Play;

namespace ExileAlmanac.Specs.Recap.Story.for_LeagueStory;

public class when_there_is_too_little_to_tell : Specification
{
    LeagueStory _story = null!;

    void Because() => _story = LeagueStory.Build("League", DateTimeOffset.UnixEpoch, [Stay(Map, Noon(1), 10, [1], 80)], [], [], [], []).Single();

    [Fact] void should_leave_out_the_parts_about_play() =>
        new object?[] { _story.First, _story.Favourite, _story.Deadliest, _story.Longest, _story.BestDay, _story.WorstDay }.ShouldEachConformTo(part => part == null);
    [Fact] void should_leave_out_the_climb() => _story.Climbs.ShouldBeEmpty();
    [Fact] void should_leave_out_the_parts_about_trade() =>
        new object?[] { _story.Richest, _story.Sale, _story.Craft, _story.Divine, _story.Mirror }.ShouldEachConformTo(part => part == null);
}
