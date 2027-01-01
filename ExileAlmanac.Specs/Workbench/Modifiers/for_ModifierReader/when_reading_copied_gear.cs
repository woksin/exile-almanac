using ExileAlmanac.Workbench.Modifiers;

namespace ExileAlmanac.Specs.Workbench.Modifiers.for_ModifierReader;

public class when_reading_copied_gear : Specification
{
    static string Copy(string lines, int level = 70, string rarity = "Rare", string itemClass = "Rings", string equipment = "Sapphire Ring") =>
        $"Item Class: {itemClass}\nRarity: {rarity}\n{(rarity == "Magic" ? equipment : $"Rune Loop\n{equipment}")}\n--------\nItem Level: {level}\n--------\n{lines}";

    [Fact]
    void should_find_a_single_tier_and_place_the_roll_in_it()
    {
        var answer = ModifierReader.Read(Copy("+10 to Strength"));
        answer.Alternatives.Length.ShouldEqual(0);
        var affix = answer.Common.Single();
        (affix.Name, affix.Side, affix.Tier, affix.TierCount, affix.BestTier).ShouldEqual(("of the Wrestler", "suffix", 7, 8, 2));
        affix.Lines.Single().Rolls.Single().ShouldEqual(new ModifierRoll("9 to 12", 10, 33));
    }

    [Theory]
    [InlineData(7)]
    [InlineData(6)]
    void should_keep_the_games_tier_and_fractured_marker(int tier)
    {
        var answer = ModifierReader.Read(Copy($"{{ Fractured Suffix Modifier \"of the Wrestler\" (Tier: {tier}) — Attribute }}\n+10(9-12) to Strength"));
        (answer.Common.Single().Tier, answer.Lines.Single().Marks).ShouldEqual((tier, "fractured"));
    }

    [Fact]
    void should_keep_both_ways_to_reach_a_summed_physical_roll()
    {
        var answer = ModifierReader.Read(Copy("65% increased Physical Damage\n+16 to Accuracy Rating", 8, itemClass: "Two Hand Maces", equipment: "Blacksmith Maul"));
        answer.Status.ShouldEqual("ambiguous");
        answer.Common.Single().Name.ShouldEqual("Squire's");
        answer.Alternatives.Select(option => option.Affixes.Single().Name).Order().ShouldEqual(["Heavy", "Serrated"]);
        answer.Alternatives.SelectMany(option => option.Affixes).SelectMany(affix => affix.Lines)
            .SelectMany(line => line.Rolls).All(roll => roll.Value is null).ShouldBeTrue();
    }

    [Fact]
    void should_cap_the_pool_at_item_level_and_omit_the_occupied_group()
    {
        var answer = ModifierReader.Read(Copy("+10 to Strength", 11));
        answer.Common.Single().BestTier.ShouldEqual(7);
        answer.Families.Any(family => family.Words.EndsWith("to Strength", StringComparison.Ordinal)).ShouldBeFalse();
        var physical = answer.Families.Single(family => family.Words.EndsWith("Physical Damage to Attacks", StringComparison.Ordinal));
        (physical.Tier, physical.TierCount, physical.NextLevel).ShouldEqual((8, 9, 16));
        ModifierReader.Read(Copy("+10 to Strength", 10)).Common.Length.ShouldEqual(0);
    }

    [Theory]
    [InlineData("Rare", false, 3, 2, "")]
    [InlineData("Magic", false, 1, 0, "")]
    [InlineData("Rare", true, 0, 0, "corrupted")]
    void should_count_room_from_rarity_and_lock_it_when_corrupted(string rarity, bool corrupted, int prefixes, int suffixes, string locked)
    {
        var lines = "+10 to Strength" + (corrupted ? "\n--------\nCorrupted" : string.Empty);
        ModifierReader.Read(Copy(lines, rarity: rarity)).Slots.ShouldEqual(new ModifierSlots(prefixes, prefixes, suffixes, suffixes, locked));
    }

    [Theory]
    [InlineData("Adds 5 to 10 Physical Damage to Attacks", "Honed", "4 to 6", "8 to 11", "Rings", "Sapphire Ring", 33)]
    [InlineData("15% reduced Attribute Requirements", "of the Worthy", "15", null, "Two Hand Maces", "Blacksmith Maul", 24)]
    [InlineData("Loads an additional bolt", "of Shelling", null, null, "Crossbows", "Siege Crossbow", 55)]
    void should_read_the_shape_of_native_stats(string line, string name, string? first, string? second, string itemClass, string equipment, int level)
    {
        var answer = ModifierReader.Read(Copy(line, level, itemClass: itemClass, equipment: equipment));
        var affix = answer.Common.Single();
        affix.Name.ShouldEqual(name);
        affix.Lines.Single().Rolls.Select(roll => roll.Range).ShouldEqual(new[] { first, second }.OfType<string>());
    }

    [Fact]
    void should_keep_a_line_outside_the_catalog_without_assigning_it_a_tier()
    {
        var answer = ModifierReader.Read(Copy("+63 to Imaginary Luck"));
        (answer.Status, answer.Common.Length, answer.Alternatives.Length).ShouldEqual(("unexplained", 0, 0));
        answer.Lines.Length.ShouldEqual(1);
    }

    [Fact]
    void should_explain_the_other_lines_when_one_is_outside_the_catalog()
    {
        var answer = ModifierReader.Read(Copy("+10 to Strength\n+63 to Imaginary Luck"));
        (answer.Status, answer.Common.Single().Name).ShouldEqual(("outside", "of the Wrestler"));
        answer.Slots.ShouldEqual(new ModifierSlots(2, 3, 1, 2, string.Empty));
    }

    [Theory]
    [InlineData("Jewels", "Ruby")]
    [InlineData("Waystones", "Waystone (Tier 10)")]
    void should_leave_other_domains_out(string itemClass, string equipment) =>
        ModifierReader.Read(Copy("+10 to Strength", itemClass: itemClass, equipment: equipment)).Status.ShouldEqual("otherDomain");

    [Theory]
    [InlineData(9, "unexplained")]
    [InlineData(10, "searchLimit")]
    void should_make_no_claims_for_an_unreasonably_large_set_of_modifiers(int pairs, string status)
    {
        var lines = string.Join('\n', Enumerable.Repeat("76% increased Physical Damage\n+58 to Accuracy Rating", pairs));
        var answer = ModifierReader.Read(Copy(lines, 82, itemClass: "Two Hand Maces", equipment: "Blacksmith Maul"), out var work);
        (answer.Status, answer.Common.Length, answer.Alternatives.Length).ShouldEqual((status, 0, 0));
        (work <= AffixSearch.WorkLimit).ShouldBeTrue();
    }
}
