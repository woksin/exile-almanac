using ExileAlmanac.Gear.LookingAt;

namespace ExileAlmanac.Specs.Gear.LookingAt.for_CopiedItemAnswer;

public class when_reading_a_copy : Specification
{
    [Theory]
    [InlineData("Item Class: Rings\nRarity: Rare\nAsh Knot\nRuby Ring", CopiedItemKind.Gear)]
    [InlineData("Item Class: Spears\nRarity: Unique\nAsh Spike\nHunting Spear", CopiedItemKind.Gear)]
    [InlineData("Item Class: Waystones\nRarity: Rare\nWaystone (Tier 8)", CopiedItemKind.Waystone)]
    [InlineData("Item Class: Stackable Currency\nRarity: Currency\nExalted Orb\n--------\nStack Size: 10/30", CopiedItemKind.Stack)]
    [InlineData("Item Class: Breachstones\nRarity: Normal\nBreachstone\n--------\nStack Size: 1/10", CopiedItemKind.Stack)]
    [InlineData("Item Class: Quest Items\nRarity: Quest\nIron Key", CopiedItemKind.Unknown)]
    [InlineData("The ring I want is rare.", CopiedItemKind.Nonsense)]
    [InlineData("Rarity: Rare", CopiedItemKind.Nonsense)]
    void should_know_which_answers_apply(string text, CopiedItemKind kind) => CopiedItemAnswer.Read(text).Kind.ShouldEqual(kind);
}
