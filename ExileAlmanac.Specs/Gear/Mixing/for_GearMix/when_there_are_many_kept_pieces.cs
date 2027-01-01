using ExileAlmanac.Gear;
using ExileAlmanac.Gear.Mixing;
using ExileAlmanac.Specs.Gear.Mixing.for_GearMix.given;

namespace ExileAlmanac.Specs.Gear.Mixing.for_GearMix;

public class when_there_are_many_kept_pieces : Specification
{
    [Theory]
    [InlineData(300_000, false)]
    [InlineData(10, true)]
    void should_report_whether_the_work_limit_was_reached(int limit, bool limited)
    {
        var result = MixItems.Find(
            [MixItems.Worn(GearSlot.Helmet, "Helmets", "Old helm"),
                .. Enumerable.Range(1, 200).Select(number => MixItems.Piece("Rings", $"Ring {number}", $"+{number} to maximum Life"))],
            new([0, 0, 0, null, 399, null, null]), limit);
        result.SearchLimited.ShouldEqual(limited);
        if (!limited)
            result.Options[0].Missing.ShouldEqual(0d);
    }
}
