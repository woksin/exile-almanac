using ExileAlmanac.Market.Exchange;
using ExileAlmanac.Market.Exchange.Looping;
using ExileAlmanac.Market.Prices.Collecting;

namespace ExileAlmanac.Specs.Market.Exchange.Looping.for_ConversionLoop;

public class when_conversions_lead_back_to_the_start : Specification
{
    static readonly DateTimeOffset _at = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    ConversionLoop[] _loops = [];

    // 1 Divine gives 400 Exalted, those give 25 Chaos, and those give 1.25 Divine. The Gem would do better, but hardly trades.
    void Because() => _loops =
    [
        .. ConversionLoop.From(new(
        [
            new(_at.AddHours(-1), [Pair(Goods.Divine, Goods.Exalted, 1000, 400_000), Pair(Goods.Exalted, Goods.Chaos, 80_000, 4000), Pair(Goods.Chaos, Goods.Divine, 40_000, 2000)]),
            new(_at, [
                Pair(Goods.Divine, Goods.Exalted, 1000, 400_000), Pair(Goods.Exalted, Goods.Chaos, 80_000, 5000), Pair(Goods.Chaos, Goods.Divine, 40_000, 2000),
                Pair("Gem", Goods.Divine, 5, 50), Pair("Gem", Goods.Exalted, 5, 1000)])
        ]))
    ];

    [Fact] void should_find_the_one_with_enough_trade() => _loops.Length.ShouldEqual(1);
    [Fact] void should_go_the_way_that_ends_above_one() => _loops[0].Steps.Select(step => step.Id).ShouldContainOnly(Goods.Exalted, Goods.Chaos, Goods.Divine);
    [Fact] void should_say_what_one_became() => _loops[0].Steps[^1].Amount.ShouldEqual(1.25);
    [Fact] void should_not_count_an_hour_that_came_out_even() => (_loops[0].HoursAbove, _loops[0].HoursSeen).ShouldEqual((1, 2));
    [Fact] void should_give_the_thinnest_trade() => _loops[0].ThinnestDivine.ShouldEqual(200);

    static ExchangePair Pair(string first, string second, double given, double got) => new(first, second, given, got, 0, 0, 0, 0);
}
