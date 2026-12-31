using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ExileAlmanac.Market.Prices;
using ExileAlmanac.Market.Prices.Collecting;

namespace ExileAlmanac.Specs.Market.Prices.Collecting.for_RecordPrices;

public class when_only_one_price_moved_enough : Specification
{
    static readonly DateTimeOffset _at = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    static readonly PriceListId _list = PriceListId.For("League", "Currency");
    readonly CommandScenario<RecordPrices> _scenario = new();

    void Establish() => _scenario.Given.ForEventSource(_list).Events(new PricesMoved("League", "Currency", [Price("orb", 100), Price("gem", 1)], _at));

    async Task Because() => await _scenario.Execute(new(
        _list, "League", "Currency", [Price("orb", 101), Price("gem", 1.1)], [new("orb", [90, 95])], _at.AddHours(1)));

    void Destroy() => _scenario.Dispose();

    [Fact] Task should_record_only_that_price() => _scenario.ShouldHaveAppendedEvent<RecordPrices, PricesMoved>(
        _list, moved => moved.Prices.Length == 1 && moved.Prices[0].ItemId == "gem");

    static SeenPrice Price(string id, double divine) => new(id, id, string.Empty, divine, 5);
}
