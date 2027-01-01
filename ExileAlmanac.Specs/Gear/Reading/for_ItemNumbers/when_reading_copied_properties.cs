using ExileAlmanac.Gear.Reading;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Specs.Gear.Reading.for_ItemNumbers;

public class when_reading_copied_properties : Specification
{
    [Theory]
    [InlineData("1,000-1,200", "Fire Damage: 10-20 (fire)|Cold Damage: 5-9 (cold)|Lightning Damage: 4-12 (lightning)", 15, 7, 8, 0)]
    [InlineData("1.000-1.200", "Elemental Damage: 10-20 (fire), 5-9 (cold), 4-12 (lightning)|Fire Damage: 10-20 (fire)", 15, 7, 8, 0)]
    [InlineData("1'000-1’200", "Elemental Damage: 10-20 (augmented), 5-9 (augmented), 4-12", 0, 0, 0, 30)]
    [InlineData("1 000-1\u202f200", "Elemental Damage: 10-20 (augmented) (fire), 5-9 (cold) (augmented), 4-12 (lightning)", 15, 7, 8, 0)]
    void should_use_only_the_copied_damage_ranges_and_attack_rate(string physical, string elements, double fire, double cold, double lightning, double unlabelled)
    {
        var copied = Items.Text("Spears", "Pine Point", [$"Physical Damage: {physical} (augmented)", .. elements.Split('|'),
            "Chaos Damage: 8-16", "Attacks per Second: 1,50 (augmented)", "Critical Hit Chance: 6.75% (augmented)",
            "Quality: +10% (augmented)", "--------", "50% increased Physical Damage", "Adds 10 to 20 Fire Damage"]);

        var damage = ItemNumbers.Of(ItemText.Parse(copied))!.Damage!;

        damage.Physical.ShouldEqual(1650m);
        damage.Fire.ShouldEqual((decimal)fire * 1.5m);
        damage.Cold.ShouldEqual((decimal)cold * 1.5m);
        damage.Lightning.ShouldEqual((decimal)lightning * 1.5m);
        damage.OtherElemental.ShouldEqual((decimal)unlabelled * 1.5m);
        damage.Elemental.ShouldEqual(45m);
        damage.Chaos.ShouldEqual(18m);
        damage.Total.ShouldEqual(1713m);
        damage.CriticalChance.ShouldEqual(6.75m);
        damage.PhysicalAtTwentyQuality.ShouldEqual(1800m);
    }

    [Theory]
    [InlineData("", 180d)]
    [InlineData("Quality: +20% (augmented)", null)]
    [InlineData("Quality: +10% (augmented)|Quality instead grants attack speed", null)]
    [InlineData("Quality: +10% (augmented)|Corrupted", null)]
    void should_only_estimate_at_twenty_quality_for_ordinary_weapons_that_can_gain_quality(string quality, double? estimate)
    {
        var copied = Items.Text("Spears", "Pine Point", ["Physical Damage: 100-200", "Attacks per Second: 1.00", .. quality.Split('|')]);
        ItemNumbers.Of(ItemText.Parse(copied))!.Damage!.PhysicalAtTwentyQuality.ShouldEqual((decimal?)estimate);
    }

    [Theory]
    [InlineData("Grants Skill: Ice Shards|Adds 15 to 30 Cold Damage to Spells")]
    [InlineData("Physical Damage: 10-20")]
    [InlineData("Attacks per Second: 1.20")]
    [InlineData("Physical Damage: 10-20|Attacks per Second: 0.00")]
    [InlineData("Physical Damage: 10-20|Attacks per Second: 1.20|Elemental Damage: 5-10 (fire), not a range")]
    [InlineData("Physical Damage: 10-20|Attacks per Second: 1.20|Unidentified")]
    void should_not_invent_damage_without_a_range_and_attack_rate(string lines)
    {
        var copied = Items.Text("Wands", "Pine Branch", lines.Split('|'));
        ItemNumbers.Of(ItemText.Parse(copied)).ShouldBeNull();
    }

    [Fact]
    void should_keep_the_defences_separate()
    {
        var copied = Items.Text("Body Armours", "Pine Coat", "Armour: 1,200 (augmented)", "Evasion Rating: 450", "Energy Shield: 85", "+25 to maximum Energy Shield");
        ItemNumbers.Of(ItemText.Parse(copied)).ShouldEqual(new ItemNumbers(null, 1200, 450, 85));
    }
}
