using ExileAlmanac.Market.Guessing;

namespace ExileAlmanac.Specs.Market.Guessing.for_PriceJudging;

public class when_judging_answers : Specification
{
    [Theory]
    [InlineData(6.0, 2.0, 1.0, 3.0)]
    [InlineData(2.0, 6.0, 3.0, 1.0)]
    void should_say_how_much_more_the_other_good_is_worth(double first, double second, params double[] expected) =>
        PriceJudging.TimesOff(QuestionKind.WorthMore, first, second, []).SequenceEqual(expected).ShouldBeTrue();

    [Theory]
    [InlineData(4.0, 1.0, 1.25, 5.0, 20.0)]
    [InlineData(10.0, 2.0, 1.0, 2.0, 8.0)]
    [InlineData(40.0, 8.0, 2.0, 1.0, 2.0)]
    [InlineData(160.0, 32.0, 8.0, 2.0, 1.0)]
    void should_measure_from_the_nearest_edge_of_a_range(double amount, params double[] expected) =>
        PriceJudging.TimesOff(QuestionKind.HowMany, 1, amount, [5, 20, 80]).SequenceEqual(expected).ShouldBeTrue();
}
