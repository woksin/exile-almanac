using ExileAlmanac.Gear;
using ExileAlmanac.Gear.Mixing;
using ExileAlmanac.Specs.Gear.Mixing.for_GearMix.given;

namespace ExileAlmanac.Specs.Gear.Mixing.for_GearMix;

public class when_several_mixes_reach_the_goal : Specification
{
    GearMix _answer = null!;

    void Because() => _answer = MixItems.Find(
        [
            MixItems.Worn(GearSlot.Helmet, "Helmets", "Old helm"),
            MixItems.Piece("Helmets", "One change", "+60 to maximum Life"),
            MixItems.Piece("Belts", "Half", "+35 to maximum Life"),
            MixItems.Piece("Boots", "Other half", "+35 to maximum Life", "Energy Shield: 20")
        ], new([0, 0, 0, null, 60, null, null]));

    [Fact] void should_prefer_one_swap_to_two_even_when_two_give_more_health() => _answer.Options.Select(option => option.Swaps.Length).ShouldEqual([1, 2]);
}
