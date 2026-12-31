using ExileAlmanac.Atlas.Bosses.Fights;
using static ExileAlmanac.Specs.Atlas.Bosses.for_BossFight.TestTries;

namespace ExileAlmanac.Specs.Atlas.Bosses.for_BossFight;

public class when_grouping_tries : Specification
{
    BossFight[] _fights = null!;
    BossTry[] _tries = null!;

    void Because()
    {
        _fights =
        [
            .. BossFight.Build(
                [
                    Stay(Arena, 1, 0, 2, deaths: 1), Stay("HideoutTest", 9, 2, 5), Stay(Arena, 1, 5, 8, deaths: 1),
                    Stay("MapUberBoss_IronCitadel", 5, 8, 20), Stay(Arena, 2, 20, 24), Stay(Arena, 3, 30, 36), Stay(Arena, 4, 40, 60)
                ],
                [])
        ];
        _tries = [.. _fights[0].Tries];
    }

    [Fact] void should_leave_out_maps_that_only_have_a_boss() => _fights.Select(fight => fight.Id).ShouldEqual([Arena]);
    [Fact] void should_join_portals_into_one_try() => (_tries.Length, _tries[0].Entries, _tries[0].Deaths, _tries[0].Seconds).ShouldEqual((4, 2, 2, 5 * 60));
    [Fact] void should_leave_a_try_still_going_on_out_of_the_times() => (_fights[0].UsualSeconds, _fights[0].LongestSeconds, _fights[0].LatestSeconds).ShouldEqual((5 * 60, 6 * 60, 6 * 60));
    [Fact] void should_only_guess_at_a_long_finished_try_without_a_death() => _tries.Select(attempt => attempt.MayBeWin).ShouldEqual([false, false, true, false]);
    [Fact] void should_not_compare_with_too_few_tries() => _fights[0].FirstTriesSeconds.ShouldBeNull();
}
