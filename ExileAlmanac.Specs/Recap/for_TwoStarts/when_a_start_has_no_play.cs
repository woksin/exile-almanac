using ExileAlmanac.Recap.ThenAndNow;

namespace ExileAlmanac.Specs.Recap.for_TwoStarts;

public class when_a_start_has_no_play : given.two_leagues
{
    TwoStarts _result = null!;

    void Because() => _result = TwoStarts.Build("default", "default", "hours", 0, [_visits[0]], _marks, []).Single();

    [Fact] void should_have_no_common_point() => _result.Now.ShouldEqual(0);
    [Fact] void should_have_no_lines_for_it() => _result.Sides[0].Lines.SelectMany(line => line.Points).ShouldBeEmpty();
    [Fact] void should_give_no_figures_for_the_other() => AtNow(_result.Sides[1], StartMeasure.Maps).ShouldBeNull();
}
