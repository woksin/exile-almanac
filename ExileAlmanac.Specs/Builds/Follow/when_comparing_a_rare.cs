using ExileAlmanac.Builds.Follow.Equipment;
using ExileAlmanac.Gear.Wanted;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Specs.Builds.Follow;

public class when_comparing_a_rare : Specification
{
    [Theory]
    [InlineData("+35% to Cold Resistance", 1)]
    [InlineData("+30% to Cold Resistance", 1)]
    [InlineData("+25% to Cold Resistance", 0)]
    [InlineData("+40% to all Elemental Resistances", 0)]
    void should_count_matching_modifiers_at_least_as_high_as_the_guide(string line, int met)
    {
        var wanted = Ring("+30% to Cold Resistance");
        var worn = Ring(line);
        GuideEquipment.LinesMet(WishMatch.ModifierLinesOf(wanted), worn).ShouldEqual(met);
    }

    static ItemText Ring(string line) => new("Rings", "Rare", "Bitter Circle", "Sapphire Ring", 65, 1, ["Requires: Level 50", line]);
}
