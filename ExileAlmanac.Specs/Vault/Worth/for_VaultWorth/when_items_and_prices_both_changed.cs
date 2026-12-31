using ExileAlmanac.Vault.Worth.Counting;
using ExileAlmanac.Vault.Worth.Listing;

namespace ExileAlmanac.Specs.Vault.Worth.for_VaultWorth;

public class when_items_and_prices_both_changed : Specification
{
    static readonly DateTimeOffset _at = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    WorthPoint _change = null!;

    // Ten orbs at 2 became fifteen at 3, and four gems at 1 were sold after rising to 1.5.
    void Because() => _change = VaultWorth.Value(
        new("League",
        [
            new(_at, [new("orb", "Orb", 10, 2), new("gem", "Gem", 4, 1)]),
            new(_at.AddDays(1), [new("orb", "Orb", 15, 3), new("gem", "Gem", 0, 1.5)])
        ]),
        []).History[1];

    [Fact] void should_value_the_new_count() => _change.Divine.ShouldEqual(45);
    [Fact] void should_give_prices_what_they_did_to_the_old_items() => _change.FromPrices.ShouldEqual(12);
    [Fact] void should_give_items_the_rest() => _change.FromItems.ShouldEqual(9);
}
