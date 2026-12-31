using System.Text.Json;
using ExileAlmanac.Market.Prices.Collecting;

namespace ExileAlmanac.Specs.Market.Prices.Collecting.for_PoeNinja;

public class when_reading_an_overview : Specification
{
    const string Overview = """
        {
          "core": { "primary": "exalted", "rates": { "divine": 0.01 } },
          "items": [ { "id": "orb", "name": "Orb" }, { "id": "free", "name": "Free" } ],
          "lines": [
            { "id": "orb", "primaryValue": 200, "volumePrimaryValue": 1000, "sparkline": { "totalChange": 100, "data": [0, 50, 100] } },
            { "id": "free", "primaryValue": 0 },
            { "id": "nameless", "primaryValue": 10 },
            { "primaryValue": 10 }
          ]
        }
        """;

    FetchedPrices _prices = null!;

    void Because() => _prices = PoeNinja.Read(JsonDocument.Parse(Overview).RootElement, unique: false);

    [Fact] void should_leave_out_lines_without_an_id_a_name_or_a_price() => _prices.Prices.Select(price => price.ItemId).ShouldEqual(["orb"]);
    [Fact] void should_convert_to_divine() => _prices.Prices[0].Divine.ShouldEqual(2d);
    [Fact] void should_work_out_the_earlier_days_from_the_changes() => _prices.Earlier[0].Divine.ShouldEqual([1d, 1.5]);
}
