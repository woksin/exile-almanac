using System.Text.Json;
using ExileAlmanac.Market.Prices.Collecting;

namespace ExileAlmanac.Specs.Market.Prices.Collecting.for_ExchangeFeed;

public class when_reading_an_hour : Specification
{
    const string Hour = """
        {
          "next_change_id": 1798722000,
          "markets": [
            {
              "league": "League",
              "market_id": "Metadata/Items/Currency/CurrencyRerollRare|Metadata/Items/Currency/CurrencyModValues",
              "market_pair": ["Metadata/Items/Currency/CurrencyRerollRare", "Metadata/Items/Currency/CurrencyModValues"],
              "volume_traded": { "Metadata/Items/Currency/CurrencyRerollRare": 90, "Metadata/Items/Currency/CurrencyModValues": 5 },
              "highest_stock": { "Metadata/Items/Currency/CurrencyRerollRare": 300, "Metadata/Items/Currency/CurrencyModValues": 40 },
              "lowest_ratio": { "Metadata/Items/Currency/CurrencyRerollRare": 16, "Metadata/Items/Currency/CurrencyModValues": 1 },
              "highest_ratio": { "Metadata/Items/Currency/CurrencyRerollRare": 20, "Metadata/Items/Currency/CurrencyModValues": 1 }
            }
          ]
        }
        """;

    static readonly DateTimeOffset _start = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    ExchangeHour _hour = new(default, []);

    void Because() => _hour = ExchangeFeed.From(JsonSerializer.Deserialize<ExchangeFeed.Published>(Hour), _start)!.Leagues["League"];

    [Fact] void should_be_dated_when_it_ended() => _hour.At.ShouldEqual(_start.AddHours(1));
    [Fact] void should_read_the_pair() => _hour.Pairs.ShouldContainOnly(new ExchangePair(Goods.Chaos, Goods.Divine, 90, 5, 300, 40, 0.05, 0.0625));
}
