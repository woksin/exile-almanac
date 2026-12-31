using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Specs.Vault.Items.for_ItemText;

public class when_parsing_copied_items : Specification
{
    const string Text = """
        Item Class: Stackable Currency
        Rarity: Currency
        Exalted Orb
        --------
        Stack Size: 1,234/5,000
        --------
        Augments a Rare item with a new random modifier
        Item Class: Rings
        Rarity: Rare
        Doom Whorl
        Sapphire Ring
        --------
        Item Level: 81
        --------
        +29% to Cold Resistance (implicit)
        --------
        +87 to maximum Life
        --------
        Note: ~price 2 divine
        """;

    ItemText[] _items = null!;

    void Because() => _items = ItemText.ParseAll(Text);

    [Fact] void should_read_both() => _items.Length.ShouldEqual(2);
    [Fact] void should_read_a_stack_with_thousands_grouped() => (_items[0].Name, _items[0].Stack).ShouldEqual(("Exalted Orb", 1234));
    [Fact] void should_tell_the_name_from_the_base() => (_items[1].Name, _items[1].Base, _items[1].Level).ShouldEqual(("Doom Whorl", "Sapphire Ring", 81));
    [Fact] void should_keep_modifiers_but_not_the_price_note() => _items[1].Lines.ShouldEqual(["+29% to Cold Resistance (implicit)", "+87 to maximum Life"]);
    [Fact] void should_ignore_a_stack_size_too_large_to_be_one() => ItemText.Parse("Rarity: Currency\nExalted Orb\n--------\nStack Size: 99999999999/10")!.Stack.ShouldEqual(1);
    [Fact] void should_not_take_other_text_for_an_item() => ItemText.Parse("hello there").ShouldBeNull();
}
