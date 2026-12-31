using ExileAlmanac.Campaign.Levelling.Guiding;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Specs.Campaign.Levelling.for_LevellingGuide;

public class when_choosing_whom_to_follow : given.two_characters
{
    static readonly IEnumerable<Visit> _slow = Play("Slow", 0, new(_coast, 30), new(_map, 5));
    static readonly IEnumerable<Visit> _quick = Play("Quick", 1, new(_coast, 10), new(_map, 5));
    static readonly IEnumerable<Visit> _given_up = Play("Given up", 2, new Stay(_coast, 2));
    static readonly IEnumerable<Visit> _current = Play("Current", 3, new Stay(_coast, 5));

    static string[] Routes(LevellingGuide guide) => [.. guide.Routes.Select(route => route.Character)];

    [Fact] void should_offer_the_fastest_to_reach_maps_first_and_then_the_newest() => Routes(Guide(_slow, _quick, _given_up, _current)).ShouldEqual(["Quick", "Given up", "Slow"]);
    [Fact] void should_have_no_one_to_follow_with_one_character() => Routes(Guide(_slow)).ShouldBeEmpty();
    [Fact] void should_guide_the_character_played_last_not_the_newest() => Guide(_slow, _quick, _given_up, Play("Quick", 4, new Stay(_map, 5))).Id.ShouldEqual("Quick");
    [Fact] void should_have_no_guide_before_the_campaign_was_played() => LevellingGuide.Build([], []).ShouldBeEmpty();
}
