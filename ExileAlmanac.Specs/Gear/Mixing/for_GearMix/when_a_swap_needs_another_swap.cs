using ExileAlmanac.Gear;
using ExileAlmanac.Gear.Mixing;
using ExileAlmanac.Specs.Gear.Mixing.for_GearMix.given;

namespace ExileAlmanac.Specs.Gear.Mixing.for_GearMix;

public class when_a_swap_needs_another_swap : Specification
{
    GearMix _answer = null!;

    void Because() => _answer = MixItems.Find(
        [
            MixItems.Worn(GearSlot.LeftRing, "Rings", "Old ring", "+75% to Fire Resistance"),
            MixItems.Worn(GearSlot.Boots, "Boots", "Old boots", "+75% to Cold Resistance"),
            MixItems.Piece("Rings", "Cold ring", "+75% to Cold Resistance", "+50 to maximum Life"),
            MixItems.Piece("Boots", "Fire boots", "+75% to Fire Resistance"),
            MixItems.Piece("Helmets", "Spare helmet", "+10 to maximum Life")
        ], new([75, 75, 0, null, 50, null, null], Locked: [GearSlot.RightRing]));

    [Fact] void should_repair_the_lost_resistance_with_a_second_swap() => _answer.Options.Single().Swaps.Select(swap => swap.After.Name)
        .ShouldEqual(["Fire boots", "Cold ring"]);

    [Fact] void should_meet_every_minimum() => _answer.Options.Single().Missing.ShouldEqual(0d);
}
