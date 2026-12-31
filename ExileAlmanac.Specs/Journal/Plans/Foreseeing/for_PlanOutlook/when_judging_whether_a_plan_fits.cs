using ExileAlmanac.Journal.Plans.Foreseeing;
using ExileAlmanac.Journal.Plans.Planning;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Specs.Journal.Plans.Foreseeing.for_PlanOutlook;

public class when_judging_whether_a_plan_fits : Specification
{
    // Maps of 4 to 7 minutes, one every 10 minutes. An earlier character took 20 minutes from level 81 to 82.
    static readonly Visit[] _visits =
    [
        Evening.Map(1, 0, 4, character: "Elder", level: 81, levels: Evening.Gained(81, 1)), Evening.Hideout(4, 10, 81, "Elder"),
        Evening.Map(2, 10, 15, character: "Elder", level: 81), Evening.Hideout(15, 20, 81, "Elder"), Evening.Map(3, 20, 27, character: "Elder", level: 82, levels: Evening.Gained(82, 21)),
        Evening.Hideout(27, 30, 81)
    ];

    static PlanOutlook Judge(int minutes, params PlannedStep[] steps) => PlanOutlook.Of(minutes, steps, _visits, Evening.Runs(_visits));
    static PlannedStep Maps(int count, Guid strategy = default) => new(PlanStepKind.Maps, count, strategy, string.Empty);
    static PlannedStep Level(int level) => new(PlanStepKind.Level, level, Guid.Empty, string.Empty);

    [Theory]
    [InlineData(60, PlanFit.Fits)]
    [InlineData(50, PlanFit.Tight)]
    [InlineData(40, PlanFit.TooMuch)]
    void should_count_the_stops_between_maps(int minutes, PlanFit fit) => (Judge(minutes, Maps(5)).Fit, Judge(minutes, Maps(5)).Seconds).ShouldEqual((fit, 50 * 60));

    [Fact] void should_say_what_the_maps_took_inside() => Judge(60, Maps(5)).Steps[0].Maps.ShouldEqual(new MapRhythm(3, 4 * 60, 7 * 60, 10 * 60));
    [Fact] void should_not_add_levels_on_top_of_maps() => Judge(60, Maps(1), Level(82)).Seconds.ShouldEqual(20 * 60);
    [Fact] void should_not_guess_at_a_level_nobody_reached() => Judge(60, Level(83)).Steps[0].Basis.ShouldEqual(EstimateBasis.NoHistory);
    [Fact] void should_know_a_level_the_character_has() => Judge(60, Level(81)).Steps[0].Basis.ShouldEqual(EstimateBasis.AlreadyThere);
    [Fact] void should_have_no_history_with_a_new_strategy() => (Judge(60, Maps(5, Guid.NewGuid())).Fit, Judge(60, Maps(5, Guid.NewGuid())).Steps[0].Basis).ShouldEqual((PlanFit.Unknown, EstimateBasis.NoHistory));
}
