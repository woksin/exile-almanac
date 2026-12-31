using ExileAlmanac.Market.Guessing;
using ExileAlmanac.Market.Guessing.Judging;
using ExileAlmanac.Market.Prices.Collecting;

namespace ExileAlmanac.Specs.Market.Guessing.Judging.for_CategoryJudgement;

public class when_comparing_later_answers_with_earlier : Specification
{
    static readonly DateTimeOffset _at = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(10, 4, 7, JudgementChange.Better)]
    [InlineData(10, 7, 4, JudgementChange.Worse)]
    [InlineData(10, 5, 7, JudgementChange.AboutTheSame)]
    [InlineData(9, 0, 9, JudgementChange.TooFewAnswers)]
    void should_only_see_a_change_when_there_is_enough(int each, int before, int after, JudgementChange change) =>
        CategoryJudgement.From([Round(1, each, after), Round(0, each, before)]).Single().Change.ShouldEqual(change);

    [Fact] void should_not_count_the_orb_a_good_is_measured_in() =>
        CategoryJudgement.From([Round(0, 4, 3)]).Single().ShouldEqual(new CategoryJudgement("Runes", 4, 3, 2, 2, 2, 1, JudgementChange.TooFewAnswers));

    static PlayedRound Round(int day, int answers, int right) => new(
        Guid.NewGuid(),
        [.. Enumerable.Range(0, answers).Select(index => new PriceGuess(
            QuestionKind.HowMany, new("rune", "Rune", "Runes", 0.1), new(Goods.Divine, "Divine Orb", "Currency", 1), [5, 20, 80], index < right ? 1 : 0))],
        _at.AddDays(day));
}
