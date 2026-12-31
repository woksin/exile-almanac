using ExileAlmanac.Builds;
using ExileAlmanac.Builds.Comparing;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Specs.Builds.Comparing.for_BuildChanges;

public class when_equipment_differs : Specification
{
    [Theory]
    [InlineData("Old Hood", "Felt Cap", true)]
    [InlineData("Old Hood", "Linen Cap", false)]
    [InlineData("New Hood", "Felt Cap", false)]
    public void should_distinguish_a_replacement_from_an_item_with_changed_lines(string name, string baseType, bool sameItem)
    {
        var change = BuildChanges.Between(
            Sheet("Old Hood", "Felt Cap", "Energy Shield: 50", "Requires: Level 20", "Sockets: S", "20% increased Energy Shield", "+10 to Spirit", "+1 to maximum Life"),
            Sheet(name, baseType, "Energy Shield: 95", "Requires: Level 30", "Sockets: S S", "50% increased Energy Shield", "+5 to maximum Life", "+2 to maximum Mana"))
            .Items.Single();

        change.SameItem.ShouldEqual(sameItem);
        change.Highlights.ShouldEqual(sameItem ? [] : [new("energy shield", 45, false), new("spirit", -10, false), new("life", 4, false)]);
        change.Lines.ShouldEqual(
        [
            new("Energy Shield: 50", "Energy Shield: 95", 45),
            new("20% increased Energy Shield", "50% increased Energy Shield", 30),
            new("+1 to maximum Life", "+5 to maximum Life", 4),
            new(string.Empty, "+2 to maximum Mana", null),
            new("+10 to Spirit", string.Empty, null)
        ]);
    }

    static BuildSheet Sheet(string name, string baseType, params string[] lines)
    {
        var item = ItemText.Parse($"Rarity: Rare\n{name}\n{baseType}\n--------\n{string.Join('\n', lines)}")!;
        return new(80, "Witch", string.Empty, string.Empty, [], [new("Helmet", item)], 0, "0_4", [], string.Empty, []);
    }
}
