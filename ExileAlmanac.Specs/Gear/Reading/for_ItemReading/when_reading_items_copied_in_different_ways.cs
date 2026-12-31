using ExileAlmanac.Gear.Reading;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Specs.Gear.Reading.for_ItemReading;

public class when_reading_items_copied_in_different_ways : Specification
{
    const string Ring = "--------\nItem Level: 79\n--------\n+8% to all Elemental Resistances (implicit)\n--------\n+12 to Strength\n5% reduced Movement Speed";

    const string Detailed = """
        Item Class: Rings
        Rarity: Rare
        Rune Loop
        Prismatic Ring
        --------
        Item Level: 79
        --------
        { Implicit Modifier — Elemental, Fire, Cold, Lightning, Resistance }
        +8(7-10)% to all Elemental Resistances
        --------
        { Fractured Suffix Modifier "of the Wrestler" (Tier: 7) — Attribute }
        +12(9-12) to Strength
        { Something Nobody Has Seen Before }
        5(8-2)% reduced Movement Speed
        A line in words nobody knows
        --------
        Note: ~price 1 divine
        """;

    ItemLine[] _detailed = null!;
    ItemLine[] _normal = null!;
    ItemLine[] _unidentified = null!;

    void Because()
    {
        _detailed = ItemReading.Read(Detailed);
        _normal = ItemReading.Read("Item Class: Helmets\nRarity: Normal\nDivine Crown\n--------\nArmour: 1,174 (augmented)\nEnergy Shield: 60 (augmented)\n--------\nItem Level: 81");
        _unidentified = ItemReading.Read("Item Class: Rings\nRarity: Magic\nSapphire Ring\n--------\nItem Level: 54\n--------\n+23% to Cold Resistance (implicit)\n--------\nUnidentified (Tier 4)");
    }

    [Theory]
    [InlineData("Item Class: Rings\nRarity: Rare\nRune Loop\nPrismatic Ring\n")]
    [InlineData("Item Class: Rings\nRarity: Rare\nYou cannot use this item. Its stats will be ignored\n--------\nRune Loop\nPrismatic Ring\n")]
    [InlineData("Item Class: Rings\nRarity: Rare\nThis item is of no use to you.\n--------\nRune Loop\nPrismatic Ring\n")]
    [InlineData("Something else entirely\nItem Class: Rings\nRarity: Rare\nRune Loop\nPrismatic Ring\n")]
    [InlineData("A heading\n--------\nItem Class: Rings\nRarity: Rare\nRune Loop\nPrismatic Ring\n")]
    void should_read_the_same_item_whatever_comes_before_its_name(string head)
    {
        var item = ItemText.Parse(head + Ring)!;
        (item.Name, item.Base, item.Level).ShouldEqual(("Rune Loop", "Prismatic Ring", 79));
        ItemReading.Read(head + Ring).Where(line => line.Kind is ItemLineKind.Implicit or ItemLineKind.Modifier).Select(line => (line.Stat, line.Numbers[0]))
            .ShouldEqual([("+#% to all Elemental Resistances", 8), ("+# to Strength", 12), ("#% increased Movement Speed", -5)]);
    }

    [Fact] void should_read_what_kind_each_line_is() => _detailed.Select(line => line.Kind)
        .ShouldEqual([ItemLineKind.Property, ItemLineKind.Implicit, ItemLineKind.Suffix, ItemLineKind.Modifier, ItemLineKind.Text]);
    [Fact] void should_take_the_roll_out_of_the_line() => (_detailed[1].Text, _detailed[1].Roll).ShouldEqual(("+8% to all Elemental Resistances", "7 to 10"));
    [Fact] void should_read_the_details() => (_detailed[2].Modifier, _detailed[2].Tier, _detailed[2].Marks).ShouldEqual(("of the Wrestler", 7, "fractured"));
    [Fact] void should_count_a_reduction_as_less_of_an_increase() => (_detailed[3].Stat, _detailed[3].Numbers[0]).ShouldEqual(("#% increased Movement Speed", -5));
    [Fact] void should_keep_lines_it_does_not_understand() => _detailed[4].Text.ShouldEqual("A line in words nobody knows");
    [Fact] void should_read_properties_with_grouped_thousands() => _normal.Take(2).Select(line => (line.Kind, line.Numbers[0])).ShouldEqual([(ItemLineKind.Property, 1174), (ItemLineKind.Property, 60)]);
    [Fact] void should_not_take_unidentified_for_a_modifier() => _unidentified[^1].Kind.ShouldEqual(ItemLineKind.Text);
}
