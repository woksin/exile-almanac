using ExileAlmanac.Gear;
using ExileAlmanac.Gear.Notebook;

namespace ExileAlmanac.Specs.Gear.Notebook.for_Wardrobe;

public class when_items_were_put_on : Specification
{
    static readonly NotebookItem _oldHelmet = Items.Kept(Items.Text("Helmets", "Old Helmet"), Items.Worn(GearSlot.Helmet, 1));
    static readonly NotebookItem _newHelmet = Items.Kept(Items.Text("Helmets", "New Helmet"), Items.Worn(GearSlot.Helmet, 3));
    static readonly NotebookItem _firstRing = Items.Kept(Items.Text("Rings", "First Ring"), Items.Worn(GearSlot.LeftRing, 1));
    static readonly NotebookItem _secondRing = Items.Kept(Items.Text("Rings", "Second Ring"), Items.Worn(GearSlot.RightRing, 1), Items.Worn(GearSlot.LeftRing, 5));
    static readonly NotebookItem _boots = Items.Kept(Items.Text("Boots", "Boots"), Items.Worn(GearSlot.Boots, 1, takenOffDay: 4));
    GearChange[] _changes = null!;

    void Because() => _changes = Wardrobe.Changes([_newHelmet, _oldHelmet, _firstRing, _secondRing, _boots]);

    [Theory]
    [InlineData(0, "")]
    [InlineData(2, "Helmet: Old Helmet, Boots: Boots, LeftRing: First Ring, RightRing: Second Ring")]
    [InlineData(3, "Helmet: New Helmet, Boots: Boots, LeftRing: First Ring, RightRing: Second Ring")]
    [InlineData(4, "Helmet: New Helmet, LeftRing: First Ring, RightRing: Second Ring")]
    [InlineData(5, "Helmet: New Helmet, LeftRing: Second Ring")]
    void should_know_what_was_worn(int day, string expected) =>
        string.Join(", ", Wardrobe.WornAt(_changes, "Mira", Items.Start.AddDays(day)).Select(change => $"{change.Slot}: {change.Item!.Item.Name}")).ShouldEqual(expected);

    [Fact] void should_know_what_was_replaced() => _changes.Single(change => change.Item == _newHelmet).Before.ShouldEqual(_oldHelmet);
    [Fact] void should_not_mix_characters() => Wardrobe.WornAt(_changes, "Someone else", Items.Start.AddDays(9)).ShouldBeEmpty();
}
