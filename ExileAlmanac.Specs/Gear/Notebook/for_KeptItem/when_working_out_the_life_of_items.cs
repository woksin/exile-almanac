using ExileAlmanac.Gear;
using ExileAlmanac.Gear.Notebook;
using ExileAlmanac.Vault.Items;
using ExileAlmanac.Vault.Sales.Listing;

namespace ExileAlmanac.Specs.Gear.Notebook.for_KeptItem;

public class when_working_out_the_life_of_items : Specification
{
    const string Detailed = """
        Item Class: Rings
        Rarity: Rare
        Doom Whorl
        Some Base
        --------
        Requires: Level 45
        --------
        Item Level: 70
        --------
        { Suffix Modifier "of Life" (Tier: 3) }
        +30(20-40) to maximum Life
        """;

    const string Unidentified = "Item Class: Rings\nRarity: Rare\nSapphire Ring\n--------\nItem Level: 70\n--------\n+20% to Cold Resistance (implicit)\n--------\nUnidentified";
    static readonly string _plain = Items.Text("Rings", "Doom Whorl", "+30 to maximum Life");
    static readonly string _otherRoll = Items.Text("Rings", "Doom Whorl", "+31 to maximum Life");

    static readonly NotebookItem _sold = Items.Kept(Detailed, Items.Worn(GearSlot.LeftRing, 1));
    static readonly NotebookItem _other = Items.Kept(_otherRoll, Items.Worn(GearSlot.LeftRing, 2));
    static readonly NotebookItem _unknown = Items.Kept(Unidentified);
    KeptItem[] _items = null!;

    void Because() => _items = KeptItem.Build(
        [_sold, _other, _unknown],
        [
            new(Guid.NewGuid(), "League", ItemText.Parse(_plain + "\n--------\nNote: ~price 2 divine")!, SaleState.Sold, [new(Items.Start.AddDays(3), 2)], 1.5, Items.Start.AddDays(4)),
            new(Guid.NewGuid(), "League", ItemText.Parse(Unidentified)!, SaleState.Offered, [new(Items.Start.AddDays(3), 1)], 0, null)
        ],
        []);

    [Fact] void should_tell_the_life_of_an_item_sold_after_it_was_worn() => Of(_sold).Life.Select(moment => moment.Kind)
        .ShouldEqual([ItemMomentKind.Kept, ItemMomentKind.PutOn, ItemMomentKind.Replaced, ItemMomentKind.Offered, ItemMomentKind.Sold]);
    [Fact] void should_know_the_sold_item_is_gone() => Of(_sold).Place.ShouldEqual(ItemPlace.Sold);
    [Fact] void should_not_take_another_roll_for_the_same_item() => Of(_other).Place.ShouldEqual(ItemPlace.Worn);
    [Fact] void should_not_match_unidentified_items() => Of(_unknown).Place.ShouldEqual(ItemPlace.Kept);

    [Theory]
    [InlineData("whorl life", "", 0, 2)]
    [InlineData("whorl helmet", "", 0, 0)]
    [InlineData("", "maximum life", 0, 2)]
    [InlineData("", "maximum life", 31, 1)]
    void should_find_items_by_words_and_modifiers(string search, string mod, double atLeast, int found) => _items.Count(item => item.Matches(search, mod, atLeast)).ShouldEqual(found);

    KeptItem Of(NotebookItem item) => _items.Single(kept => kept.Id == item.Id);
}
