using Cratis.Chronicle.Testing.EventSequences;
using ExileAlmanac.Market.Prices;
using ExileAlmanac.Market.Prices.Collecting;
using ExileAlmanac.Workbench.Crafts;
using ExileAlmanac.Workbench.Crafts.Listing;
using ExileAlmanac.Workbench.Crafts.Spending;

namespace ExileAlmanac.Specs.Workbench.Crafts.Spending.for_SpendOnCraft;

public class when_another_league_has_the_item_at_another_price : Specification
{
    static readonly DateTimeOffset _at = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    readonly CraftId _craft = Guid.NewGuid();
    readonly EventScenario _prices = new();
    CraftMaterialSpent _spent = null!;

    void Establish()
    {
        _prices.Given.ForEventSource(PriceListId.For("Other", "Currency")).Events(new PricesMoved("Other", "Currency", [Orb(9)], _at));
        _prices.Given.ForEventSource(PriceListId.For("League", "Currency")).Events(new PricesMoved("League", "Currency", [Orb(3)], _at));
    }

    async Task Because()
    {
        var craft = new Craft(_craft, "League", "A ring", null, 1, CraftState.Underway, [], 1, 0, string.Empty, _at, null);
        _spent = (await new SpendOnCraft(_craft, "orb", 2, string.Empty).Handle(craft, _prices.ReadModels, TimeProvider.System)).GetResult();
    }

    void Destroy() => _prices.Dispose();

    [Fact] void should_record_the_price_in_the_league_of_the_craft() => _spent.DivineEach.ShouldEqual(3);

    static SeenPrice Orb(double divine) => new("orb", "Orb", string.Empty, divine, 5);
}
