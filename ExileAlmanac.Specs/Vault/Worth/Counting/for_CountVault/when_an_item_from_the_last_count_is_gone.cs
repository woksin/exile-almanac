using Cratis.Chronicle.Testing.EventSequences;
using ExileAlmanac.Market.Prices;
using ExileAlmanac.Market.Prices.Collecting;
using ExileAlmanac.Vault.Worth.Counting;
using ExileAlmanac.Vault.Worth.Listing;

namespace ExileAlmanac.Specs.Vault.Worth.Counting.for_CountVault;

public class when_an_item_from_the_last_count_is_gone : Specification
{
    static readonly DateTimeOffset _at = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    readonly EventScenario _prices = new();
    VaultCounted _counted = null!;

    void Establish() => _prices.Given.ForEventSource(PriceListId.For("League", "Currency")).Events(
        new PricesMoved("League", "Currency", [new("orb", "Orb", string.Empty, 3, 5), new("gem", "Gem", string.Empty, 2, 5)], _at));

    async Task Because()
    {
        var before = new VaultLedger("League", [new(_at.AddDays(-1), [new("orb", "Orb", 4, 1), new("gem", "Gem", 1, 1)])]);
        _counted = (await new CountVault("League", [new("gem", 5)]).Handle(before, _prices.ReadModels, TimeProvider.System)).GetResult();
    }

    void Destroy() => _prices.Dispose();

    [Fact] void should_count_everything_at_the_price_it_has_now() =>
        _counted.Items.ShouldContainOnly([new CountedItem("gem", "Gem", 5, 2), new CountedItem("orb", "Orb", 0, 3)]);
}
