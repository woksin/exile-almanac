using ExileAlmanac.Market.Exchange;
using ExileAlmanac.Market.Exchange.Trading;
using ExileAlmanac.Market.Prices.Collecting;

namespace ExileAlmanac.Specs.Market.Exchange.Trading.for_ItemTrade;

public class when_an_item_was_paid_in_several_ways : Specification
{
    static readonly DateTimeOffset _at = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    ItemTrade _trade = null!;

    // An Exalted Orb is worth 0.01 in the first hour and 0.02 in the second. The Rune is published as the second of its pair with them.
    void Because() => _trade = ItemTrade.From(
        new(
        [
            new(_at.AddHours(-1), [new(Goods.Divine, Goods.Exalted, 10, 1000, 0, 0, 90, 110), new(Goods.Exalted, "Rune", 1000, 10, 0, 50, 0.005, 0.02)]),
            new(_at, [
                new(Goods.Divine, Goods.Exalted, 10, 500, 0, 0, 40, 60), new(Goods.Exalted, "Rune", 500, 10, 0, 30, 0.01, 0.04),
                new("Rune", Goods.Divine, 20, 40, 90, 0, 1, 3), new("Rune", "Oddity", 5, 5, 0, 0, 1, 1), new("Rune", Goods.Chaos, 0, 0, 40, 0, 0, 0)])
        ]),
        "Rune").Single();

    [Fact] void should_value_each_hour_by_that_hours_rates() => Paid(Goods.Exalted).DivineEach.ShouldEqual(1);
    [Fact] void should_turn_a_reversed_pair_round() => (Paid(Goods.Exalted).Rate, Paid(Goods.Exalted).LowestRate, Paid(Goods.Exalted).HighestRate).ShouldEqual((75, 25, 100));
    [Fact] void should_say_what_got_sellers_the_most() => _trade.Dearest!.Id.ShouldEqual(Goods.Divine);
    [Fact] void should_say_what_cost_buyers_the_least() => _trade.Cheapest!.Id.ShouldEqual(Goods.Exalted);
    [Fact] void should_leave_out_a_payment_nobody_can_value() => _trade.Payments.Length.ShouldEqual(2);
    [Fact] void should_compare_the_latest_offers_with_the_pace_of_the_day() => (_trade.OnOffer, _trade.CountPerHour).ShouldEqual((160, 22.5));
    [Fact] void should_give_the_trade_of_each_hour() => _trade.Day.Select(hour => hour.Divine).ShouldContainOnly(10, 50);

    PaymentTrade Paid(string payment) => _trade.Payments.Single(candidate => candidate.Id == payment);
}
