using ExileAlmanac.Market.Guessing;

namespace ExileAlmanac.Specs.Market.Guessing.for_PriceJudging;

public class when_judging_answers : Specification
{
    [Theory]
    [InlineData(6, 2, 1, 3)]
    [InlineData(2, 6, 3, 1)]
    void should_say_how_much_more_the_other_good_is_worth(double first, double second, params double[] expected) =>
        PriceJudging.TimesOff(QuestionKind.WorthMore, first, second, []).SequenceEqual(expected).ShouldBeTrue();

    [Theory]
    [InlineData(4, 1, 1.25, 5, 20)]
    [InlineData(10, 2, 1, 2, 8)]
    [InlineData(40, 8, 2, 1, 2)]
    [InlineData(160, 32, 8, 2, 1)]
    void should_measure_from_the_nearest_edge_of_a_range(double amount, params double[] expected) =>
        PriceJudging.TimesOff(QuestionKind.HowMany, 1, amount, [5, 20, 80]).SequenceEqual(expected).ShouldBeTrue();
}
