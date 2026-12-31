using ExileAlmanac.Market.Guessing;
using ExileAlmanac.Market.Guessing.Drawing;
using ExileAlmanac.Market.Prices.Collecting;
using ExileAlmanac.Market.Prices.Listing;

namespace ExileAlmanac.Specs.Market.Guessing.Drawing.for_PriceRound;

public class when_drawing_a_round : Specification
{
    static readonly DateTimeOffset _now = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    static readonly PricedItem[] _orbs = [Item(Goods.Divine, 1, 500, 40), Item(Goods.Exalted, 0.005, 500), Item(Goods.Chaos, 0.05, 500)];
    static readonly PricedItem[] _goods = [.. Enumerable.Range(0, 60).Select(index => Item($"good-{index:00}", 0.002 * Math.Pow(1.15, index), 50))];
    static readonly PricedItem[] _unfair = [Item("hardly-traded", 0.3, 0.5), Item("one-a-day", 60, 3), Item("long-ago", 0.3, 50, 8)];
    PriceRound[] _rounds = [];

    void Because() => _rounds = [.. Enumerable.Range(1, 50).Select(seed => Draw(seed, [.. _orbs, .. _goods, .. _unfair]))];

    [Fact] void should_always_ask_ten_questions() => _rounds.All(round => round.Questions.Length == 10).ShouldBeTrue();
    [Fact] void should_leave_out_goods_without_a_fair_price() =>
        _rounds.SelectMany(round => round.Questions).Any(question => _unfair.Any(item => item.ItemId == question.First.Id || item.ItemId == question.Second.Id)).ShouldBeFalse();
    [Fact] void should_only_ask_about_goods_worth_telling_apart() => _rounds.SelectMany(Ratios).All(ratio => ratio >= 1.25).ShouldBeTrue();
    [Fact] void should_ask_about_closer_goods_as_it_goes_on() =>
        _rounds.Select(Ratios).All(ratios => ratios.Zip(ratios.Skip(1)).All(step => step.First > step.Second)).ShouldBeTrue();
    [Fact] void should_have_one_right_answer_to_each_question() =>
        _rounds.SelectMany(round => round.Questions).All(question => question.TimesOff.Count(times => times <= 1) == 1).ShouldBeTrue();
    [Fact] void should_keep_amounts_clear_of_the_edges() =>
        _rounds.SelectMany(round => round.Questions).All(question => question.TimesOff.Where(times => times > 1).All(times => times >= 1.09)).ShouldBeTrue();
    [Fact] void should_not_put_the_right_range_in_the_same_place_every_time() =>
        _rounds.SelectMany(round => round.Questions).Where(question => question.Kind == QuestionKind.HowMany)
            .Select(question => Array.FindIndex(question.TimesOff, times => times <= 1)).Distinct().Count().ShouldEqual(4);
    [Fact] void should_draw_the_same_round_again_for_a_seed() => Names(Draw(7, [.. _goods.Reverse(), .. _orbs])).ShouldEqual(Names(Draw(7, [.. _orbs, .. _goods])));
    [Fact] void should_draw_another_round_for_another_seed() => Names(_rounds[0]).ShouldNotEqual(Names(_rounds[1]));
    [Fact] void should_ask_nothing_when_there_are_too_few_goods() => Draw(1, [.. _orbs, .. _goods.Take(5)]).Questions.ShouldBeEmpty();
    [Fact] void should_say_when_the_latest_price_is_from() => _rounds[0].PricedAt.ShouldEqual(_now);

    static PriceRound Draw(int seed, PricedItem[] items) => PriceRound.From([new PriceList("list", "League", "Currency", items)], "League", seed, _now);

    static double[] Ratios(PriceRound round) =>
        [.. round.Questions.Where(question => question.Kind == QuestionKind.WorthMore).Select(question => question.TimesOff.Max())];

    static string Names(PriceRound round) => string.Join(',', round.Questions.Select(question => $"{question.First.Id}/{question.Second.Id}/{string.Join('-', question.Edges)}"));

    static PricedItem Item(string id, double divine, double volume, int daysAgo = 0)
    {
        PricePoint[] points = [new(_now.AddDays(-daysAgo), divine)];
        return new(id, id, divine, volume, points, points);
    }
}
