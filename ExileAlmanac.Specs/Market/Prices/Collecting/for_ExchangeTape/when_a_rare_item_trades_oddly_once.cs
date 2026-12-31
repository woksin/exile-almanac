using ExileAlmanac.Market.Prices;
using ExileAlmanac.Market.Prices.Collecting;

namespace ExileAlmanac.Specs.Market.Prices.Collecting.for_ExchangeTape;

public class when_a_rare_item_trades_oddly_once : Specification
{
    static readonly DateTimeOffset _at = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    readonly ExchangeTape _tape = new();
    Dictionary<string, SeenPrice> _prices = [];

    void Establish()
    {
        _tape.Add(new(_at.AddDays(-1), [Traded("Gem", 1, 100)]));
        _tape.Add(new(_at.AddHours(-1), [Traded("Gem", 3, 9), Traded("Orb", 10, 50)]));
        _tape.Add(new(_at, [Traded("Gem", 1, 1), Traded("Orb", 10, 20), Traded("Dust", 1, 0.01), Traded(Goods.Exalted, 300, 1), new("Scroll", Goods.Exalted, 100, 300, 0, 0, 0, 0)]));
    }

    void Because() => _prices = _tape.Prices().ToDictionary(price => price.ItemId);

    [Fact] void should_price_it_over_the_whole_day() => _prices["Gem"].Divine.ShouldEqual(2.5);
    [Fact] void should_price_a_busy_item_by_its_latest_hour() => _prices["Orb"].Divine.ShouldEqual(2);
    [Fact] void should_price_what_is_paid_in_exalted_orbs() => _prices["Scroll"].Divine.ShouldEqual(0.01);
    [Fact] void should_leave_out_what_hardly_trades() => _prices.ContainsKey("Dust").ShouldBeFalse();

    static ExchangePair Traded(string item, double count, double divine) => new(item, Goods.Divine, count, divine, 0, 0, 0, 0);
}
