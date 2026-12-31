using ExileAlmanac.Campaign.Levelling.Guiding;

namespace ExileAlmanac.Specs.Campaign.Levelling.for_LevellingGuide;

public class when_the_character_goes_another_way : given.two_characters
{
    LevellingGuide _guide = null!;
    GuideRoute _route = null!;

    void Because()
    {
        _guide = Guide(
            Play("Earlier", 0,
                new(_coast, 10, Levels: 2), new(_town, 5), new(_woods, 10, Levels: 1, Deaths: 1), new(_crypt, 20, Rewards: ["Point", "Point"]),
                new(_woods, 5, Deaths: 1), new(_vale, 10, Rewards: ["Spirit"]), new(_town, 5, Rewards: ["Charm"]), new(_map, 10)),
            Play("Current", 1, new(_coast, 12, Levels: 1), new(_cave, 3), new(_crypt, 10, Rewards: ["Point"]), new(_coast, 5)));
        _route = _guide.Routes.Single();
    }

    [Fact] void should_keep_the_order_the_earlier_character_went() => _route.Areas.Select(area => area.Name).ShouldEqual(["Coast", "Woods", "Crypt", "Vale"]);
    [Fact] void should_say_when_and_at_what_level_it_first_came_there() => _route.Areas.Select(area => area.Reached).ShouldEqual([new(0, 1), new(15 * 60, 3), new(25 * 60, 4), new(50 * 60, 4)]);
    [Fact] void should_add_up_its_visits() => (_route.Areas[1].Seconds, _route.Areas[1].Visits, _route.Areas[1].Deaths).ShouldEqual((15 * 60, 2, 2));
    [Fact] void should_tell_skipped_areas_from_those_ahead() => _route.Areas.Select(area => area.Progress).ShouldEqual([AreaProgress.Here, AreaProgress.Skipped, AreaProgress.Entered, AreaProgress.Ahead]);
    [Fact] void should_say_when_the_current_one_came_there() => _route.Areas.Select(area => area.ReachedNow).ShouldEqual([new(0, 1), null, new(15 * 60, 2), null]);
    [Fact] void should_name_areas_only_the_current_one_entered() => _route.OnlyNow.ShouldEqual(["Cave"]);
    [Fact] void should_count_a_reward_given_twice_once_for_each_time_it_was_taken() => _route.Areas.Select(area => area.Untaken.Length).ShouldEqual([0, 0, 1, 1]);
    [Fact] void should_not_lose_a_reward_taken_in_town() => _route.UntakenElsewhere.Select(reward => reward.Text).ShouldEqual(["Charm"]);
}
