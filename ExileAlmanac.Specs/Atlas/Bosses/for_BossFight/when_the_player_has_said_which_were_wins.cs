using ExileAlmanac.Atlas.Bosses.Fights;
using static ExileAlmanac.Specs.Atlas.Bosses.for_BossFight.TestTries;

namespace ExileAlmanac.Specs.Atlas.Bosses.for_BossFight;

public class when_the_player_has_said_which_were_wins : Specification
{
    BossFight _fight = null!;

    void Because() => _fight = BossFight.Build(
        [
            Stay(Arena, 1, 0, 1, deaths: 1), Stay(Arena, 2, 10, 12, deaths: 1), Stay(Arena, 3, 20, 23, deaths: 1), Stay(Arena, 4, 30, 37),
            Stay(Arena, 5, 40, 46, deaths: 1), Stay(Arena, 6, 50, 55), Stay("HideoutTest", 9, 55, 60)
        ],
        [new($"{Arena}:2", false, string.Empty), new($"{Arena}:6", true, string.Empty), new($"{Arena}:4", true, "Stayed close")]).Single();

    [Fact] void should_count_tries_up_to_and_with_the_first_win() => _fight.TriesToFirstWin.ShouldEqual(4);
    [Fact] void should_add_up_only_the_time_inside_until_then() => _fight.SecondsToFirstWin.ShouldEqual(13 * 60);
    [Fact] void should_count_what_came_after() => (_fight.Wins, _fight.TriesSinceFirstWin).ShouldEqual((2, 2));
    [Fact] void should_compare_the_last_three_with_the_first_three() =>
        (_fight.FirstTriesSeconds, _fight.LastTriesSeconds, _fight.FirstTriesDeaths, _fight.LastTriesDeaths).ShouldEqual((2 * 60, 6 * 60, 3, 1));
}
