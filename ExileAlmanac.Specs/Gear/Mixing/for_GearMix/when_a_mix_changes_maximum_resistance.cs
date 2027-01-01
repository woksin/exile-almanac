using ExileAlmanac.Gear;
using ExileAlmanac.Gear.Mixing;
using ExileAlmanac.Gear.Reading;
using ExileAlmanac.Specs.Gear.Mixing.for_GearMix.given;

namespace ExileAlmanac.Specs.Gear.Mixing.for_GearMix;

public class when_a_mix_changes_maximum_resistance : Specification
{
    GearMix _answer = null!;

    void Because() => _answer = MixItems.Find(
        [
            MixItems.Worn(GearSlot.Helmet, "Helmets", "Old helm", "Requires: 25 Str", "+89% to Fire Resistance"),
            MixItems.Piece("Rings", "Hot ring", "+5% to Maximum Fire Resistance", "+10 to Strength")
        ], new([80, 0, 0, null, null, null, null]));

    [Fact] void should_count_the_new_maximum() => _answer.Options.Single().Stats.Single(row => row.Stat == GearStat.FireResistance).After.ShouldEqual(80d);
    [Fact] void should_flag_requirements_on_unchanged_pieces_when_attributes_change() => _answer.Options.Single().RequirementsToCheck.Length.ShouldEqual(1);
}
