using ExileAlmanac.Gear;
using ExileAlmanac.Gear.Mixing;
using ExileAlmanac.Specs.Gear.Mixing.for_GearMix.given;

namespace ExileAlmanac.Specs.Gear.Mixing.for_GearMix;

public class when_not_every_minimum_can_be_reached : Specification
{
    [Theory]
    [InlineData(false, 10, 40)]
    [InlineData(true, 10, 50)]
    void should_use_each_ring_once_and_leave_a_locked_slot_alone(bool locked, double expectedMissing, int life)
    {
        var ring = MixItems.Piece("Rings", "One ring", $"+{life} to maximum Life");
        var result = MixItems.Find(
            [MixItems.Worn(GearSlot.Helmet, "Helmets", "Old helm"), ring, MixItems.Piece("Rings", "Second ring", "+10 to maximum Life")],
            new([0, 0, 0, null, 60, null, null], Locked: locked ? [GearSlot.RightRing] : []));
        var best = result.Options[0];
        best.Missing.ShouldEqual(expectedMissing);
        best.Swaps.Count(swap => swap.After.Id == ring.Id.Value).ShouldEqual(1);
        best.Swaps.Length.ShouldEqual(locked ? 1 : 2);
        if (locked)
            best.Swaps.Single().Slot.ShouldEqual(GearSlot.LeftRing);
    }

    [Theory]
    [InlineData(null, 30)]
    [InlineData(59, 30)]
    [InlineData(60, 0)]
    void should_leave_a_piece_out_until_the_character_meets_its_level(int? level, double expectedMissing)
    {
        var result = MixItems.Find(
            [
                MixItems.Worn(GearSlot.Helmet, "Helmets", "Old helm"),
                MixItems.Piece("Helmets", "Higher level", "Requires: Level 60, 25 Str", "+60 to maximum Life"),
                MixItems.Piece("Helmets", "Lower level", "Requires: Level 40", "+30 to maximum Life")
            ], new([0, 0, 0, null, 60, null, null], Level: level));
        result.Options[0].Missing.ShouldEqual(expectedMissing);
    }
}
