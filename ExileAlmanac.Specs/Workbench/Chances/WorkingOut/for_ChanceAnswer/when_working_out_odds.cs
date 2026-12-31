using ExileAlmanac.Workbench.Chances.WorkingOut;

namespace ExileAlmanac.Specs.Workbench.Chances.WorkingOut.for_ChanceAnswer;

public class when_working_out_odds : Specification
{
    ChanceAnswer _answer = null!;

    void Because() => _answer = ChanceAnswer.WorkOut(10, 10, 2, 0);

    [Fact] void should_know_the_chance_of_at_least_one() => _answer.AtLeastOne.ShouldBeInRange(0.65131, 0.65133);
    [Fact] void should_know_the_chance_of_two_or_more() => _answer.AtLeastWanted.ShouldBeInRange(0.26390, 0.26391);
    [Fact] void should_know_how_many_tries_it_takes() => (_answer.HalfTries, _answer.NinetyTries, _answer.NinetyNineTries).ShouldEqual((7, 22, 44));
    [Fact] void should_draw_nearly_every_outcome() => _answer.Bars.Sum(bar => bar.Chance).ShouldBeInRange(0.998, 1);
    [Fact] void should_hold_for_very_many_tries() => ChanceAnswer.WorkOut(50, 100_000, 50_000, 0).AtLeastWanted.ShouldBeInRange(0.5012, 0.5013);
    [Fact] void should_be_certain_at_a_hundred_percent() => ChanceAnswer.WorkOut(100, 3, 3, 3).AtLeastWanted.ShouldEqual(1);

    [Theory]
    [InlineData(10, 10, 0, Luck.Ordinary)]
    [InlineData(1, 300, 0, Luck.Unlucky)]
    [InlineData(1, 500, 0, Luck.VeryUnlucky)]
    [InlineData(1, 20, 2, Luck.Lucky)]
    [InlineData(1, 20, 3, Luck.VeryLucky)]
    void should_judge_what_the_player_got(double percent, int tries, int got, Luck luck) => ChanceAnswer.WorkOut(percent, tries, 1, got).Luck.ShouldEqual(luck);
}
