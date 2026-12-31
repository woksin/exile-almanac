using ExileAlmanac.Atlas.Strategies.Listing;
using ExileAlmanac.Journal.Plans.Listing;
using ExileAlmanac.Journal.Plans.Planning;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Specs.Journal.Plans.Listing.for_PlanProgress;

public class when_play_follows_a_plan : Specification
{
    static readonly Strategy _breach = new(Guid.NewGuid(), "Breach", string.Empty, Evening.Noon.AddMinutes(30), null);

    // Seed 1 was opened before the plan; seed 5 is where the player was last seen, so it is not finished.
    static readonly Visit[] _visits =
    [
        Evening.Map(1, 0, 12), Evening.Hideout(12, 20), Evening.Map(2, 20, 25), Evening.Map(3, 31, 36, levels: Evening.Gained(81, 33)),
        Evening.Map(4, 40, 45, "Crypt"), Evening.Map(5, 50, 55, "Keep")
    ];

    PlanProgress _plan = null!;

    void Because() => _plan = PlanProgress.Follow(
        [
            new(Guid.NewGuid(), Evening.Noon.AddMinutes(10), 60,
                [
                    new(PlanStepKind.Maps, 2, Guid.Empty, string.Empty), new(PlanStepKind.Maps, 1, _breach.Id.Value, string.Empty), new(PlanStepKind.Level, 81, Guid.Empty, string.Empty),
                    new(PlanStepKind.Level, 40, Guid.Empty, string.Empty), new(PlanStepKind.Area, 0, Guid.Empty, "Keep"), new(PlanStepKind.Own, 0, Guid.Empty, "Sort the stash")
                ],
                [new(5, Evening.Noon.AddMinutes(14))], null)
        ],
        _visits, Evening.Runs(_visits, _breach), [_breach], Evening.Noon.AddMinutes(56)).Single();

    [Fact] void should_count_each_finished_map_once_and_the_strategy_first() => _plan.Steps.Take(2).Select(step => step.Done).ShouldEqual([2, 2]);
    [Fact] void should_date_the_maps_by_the_last_one_needed() => _plan.Steps[0].DoneAt.ShouldEqual(Evening.Noon.AddMinutes(45));
    [Fact] void should_tick_the_level_when_it_was_gained() => _plan.Steps[2].DoneAt.ShouldEqual(Evening.Noon.AddMinutes(33));
    [Fact] void should_not_tick_a_lower_level_the_character_already_had() => _plan.Steps[3].DoneAt.ShouldBeNull();
    [Fact] void should_tick_the_area_when_it_was_entered() => _plan.Steps[4].DoneAt.ShouldEqual(Evening.Noon.AddMinutes(50));
    [Fact] void should_say_which_ticks_are_the_players_word() => _plan.Steps.Select(step => step.TickedByPlayer).ShouldEqual([false, false, false, false, false, true]);
    [Fact] void should_only_count_time_after_the_plan_was_made() => _plan.SecondsPlayed.ShouldEqual((2 + 8 + 5 + 5 + 5 + 5) * 60);
}
