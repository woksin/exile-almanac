using ExileAlmanac.Recap.ThenAndNow;

namespace ExileAlmanac.Specs.Recap.for_TwoStarts;

public class when_lining_up_on_days : given.two_leagues
{
    TwoStarts _result = null!;

    void Because() => _result = Compare("days");

    // The later league was last seen 13.5 hours after the midnight it began at, so the earlier one has only its first day by then.
    [Fact] void should_stop_at_the_shorter_side() => _result.Now.ShouldEqual(13.5 / 24);
    [Fact] void should_count_only_the_first_day_of_the_earlier_league() => AtNow(_result.Sides[1], StartMeasure.Maps).ShouldEqual(1);
    [Fact] void should_count_the_deaths_of_the_later_league() => AtNow(_result.Sides[0], StartMeasure.Deaths).ShouldEqual(2);
}
