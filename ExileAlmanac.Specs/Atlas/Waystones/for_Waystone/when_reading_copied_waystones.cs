using ExileAlmanac.Atlas.Waystones;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Specs.Atlas.Waystones.for_Waystone;

public class when_reading_copied_waystones : Specification
{
    // The layout of a sample posted for game version 0.5, copied with advanced descriptions on.
    const string Detailed = """
        Item Class: Waystones
        Rarity: Rare
        Abandoned Bearings
        Waystone (Tier 15)
        --------
        Revives Available: 0 (augmented)
        Waystone Drop Chance: +125% (augmented)
        --------
        Item Level: 80
        --------
        { Prefix Modifier "Tough" (Tier: 1) }
        25(20-25)% more Monster Life
        { Suffix Modifier "of Flames" (Tier: 1) }
        Area has patches of Ignited Ground
        --------
        Can be used in a Map Device, allowing you to enter a Map. Waystones can only be used once.
        --------
        Corrupted
        """;

    Waystone _stone = null!;

    void Because() => _stone = Read(Detailed)!;

    static Waystone? Read(string text) => Waystone.From(ItemText.Parse(text)!);

    [Fact] void should_read_what_it_is() => (_stone.Name, _stone.Tier, _stone.Corrupted, _stone.Unidentified).ShouldEqual(("Abandoned Bearings", 15, true, false));
    [Fact] void should_keep_only_the_modifiers_as_modifiers() => _stone.Modifiers.Select(line => line.Text).ShouldEqual(["25% more Monster Life", "Area has patches of Ignited Ground"]);
    [Fact] void should_read_the_rolled_number_and_not_its_range() => (_stone.Modifiers[0].Value, _stone.Modifiers[0].Pattern).ShouldEqual((25d, "#% more Monster Life"));
    [Fact] void should_keep_the_properties_apart() => _stone.Properties.Select(line => line.Text).ShouldEqual(["Revives Available: 0", "Waystone Drop Chance: +125%"]);
    [Fact] void should_find_the_tier_of_a_magic_one_in_its_name() => Read("Rarity: Magic\nTough Waystone (Tier 4) of Flames")!.Tier.ShouldEqual(4);
    [Fact] void should_find_the_tier_on_a_line_of_its_own() => Read("Item Class: Waystones\nRarity: Rare\nGrim Path\n--------\nWaystone Tier: 7\n--------\nUnidentified")!.Tier.ShouldEqual(7);
    [Fact] void should_not_take_another_item_for_a_waystone() => Read("Item Class: Rings\nRarity: Rare\nDoom Whorl\nSapphire Ring").ShouldBeNull();
}
