using ExileAlmanac.Recap.ThenAndNow;

namespace ExileAlmanac.Specs.Recap.for_TwoStarts;

public class when_lining_up_on_hours_played : given.two_leagues
{
    TwoStarts _result = null!;

    void Because() => _result = Compare("hours");

    [Fact] void should_stop_at_the_shorter_side() => _result.Now.ShouldEqual(1.5);
    [Fact] void should_put_the_latest_league_first() => _result.Sides[0].Start.Id.ShouldEqual("league:2026-12-10");
    [Fact] void should_count_the_earlier_maps_up_to_that_point() => AtNow(_result.Sides[1], StartMeasure.Maps).ShouldEqual(2);
    [Fact] void should_give_the_earlier_level_at_that_point() => AtNow(_result.Sides[1], StartMeasure.Level).ShouldEqual(20);
    [Fact] void should_keep_the_longer_side_to_its_own_end() => _result.Sides[1].Length.ShouldEqual(3);
}
