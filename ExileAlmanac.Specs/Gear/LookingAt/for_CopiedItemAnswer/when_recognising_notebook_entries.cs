using ExileAlmanac.Gear.Keeping;
using ExileAlmanac.Gear.LookingAt;
using ExileAlmanac.Gear.Notebook;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Specs.Gear.LookingAt.for_CopiedItemAnswer;

public class when_recognising_notebook_entries : Specification
{
    const string Ring = "Item Class: Rings\nRarity: Rare\nAsh Knot\nRuby Ring\n--------\nItem Level: 75\n--------\n";
    const string Plain = Ring + "+12 to Strength";
    const string Detailed = Ring + "{ Suffix Modifier \"of the Wrestler\" (Tier: 7) }\n+12(9-12) to Strength";

    static readonly DateTimeOffset _then = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    void should_find_the_latest_kept_match_not_the_latest_copy()
    {
        var match = Entry(Plain, 1);
        var result = CopiedItemAnswer.Read(Detailed).WithNotebook([
            Entry(Plain, 0), match, Entry(Detailed, 2) with { Discarded = true }, Entry(Ring + "+11 to Strength", 3)]);

        result.Kept.ShouldEqual(new NotebookCopy(match.Id, match.KeptAt));
    }

    [Theory]
    [InlineData(Ring + "Unidentified")]
    [InlineData("Item Class: Stackable Currency\nRarity: Currency\nExalted Orb\n--------\nStack Size: 10/30")]
    void should_not_claim_to_recognise_indistinguishable_copies(string text) =>
        CopiedItemAnswer.Read(text).WithNotebook([Entry(text, 0)]).Kept.ShouldBeNull();

    static NotebookItem Entry(string text, int day) => new(Guid.NewGuid(), text, ItemText.Parse(text)!, ItemOrigin.Unknown, 0, string.Empty, string.Empty, _then.AddDays(day), [], false);
}
