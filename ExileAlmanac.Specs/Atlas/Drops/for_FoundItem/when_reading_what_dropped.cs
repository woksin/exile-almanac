using ExileAlmanac.Atlas.Drops;

namespace ExileAlmanac.Specs.Atlas.Drops.for_FoundItem;

public class when_reading_what_dropped : Specification
{
    [Theory]
    [InlineData("Divine Orb", "Divine Orb", 1)]
    [InlineData(" 3 Divine Orb ", "Divine Orb", 3)]
    [InlineData("3x Divine Orb", "Divine Orb", 3)]
    [InlineData("Divine Orb x12", "Divine Orb", 12)]
    [InlineData("Item Class: Stackable Currency\r\nRarity: Currency\r\nDivine Orb\r\n--------\r\nStack Size: 4/10", "Divine Orb", 4)]
    void should_know_the_name_and_how_many(string text, string name, int count) => (FoundItem.Read(text)!.Name, FoundItem.Read(text)!.Stack).ShouldEqual((name, count));

    [Theory]
    [InlineData("")]
    [InlineData("12")]
    [InlineData("0 Divine Orb")]
    [InlineData("Divine Orb\nChaos Orb")]
    void should_not_guess(string text) => FoundItem.Read(text).ShouldBeNull();
}
