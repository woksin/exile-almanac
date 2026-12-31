using ExileAlmanac.Atlas.Waystones;
using ExileAlmanac.Atlas.Waystones.Listing;

namespace ExileAlmanac.Specs.Atlas.Waystones.for_WaystoneRule;

public class when_matching_a_line : Specification
{
    [Theory]
    [InlineData("monster life", null, null, "25% more Monster Life", true)]
    [InlineData("#% more monster life", 25.0, null, "25(20-25)% more Monster Life", true)]
    [InlineData("monster life", 26.0, null, "25% more Monster Life", false)]
    [InlineData("monster life", null, 25.0, "25% more Monster Life", true)]
    [InlineData("monster life", null, 24.0, "25% more Monster Life", false)]
    [InlineData("maximum resistances", -10.0, -5.0, "-8% maximum Player Resistances", false)]
    [InlineData("maximum player resistances", -10.0, -5.0, "-8(-10--5)% maximum Player Resistances", true)]
    [InlineData("drop chance", 100.0, 200.0, "Waystone Drop Chance: +125% (augmented)", true)]
    [InlineData("Waystone Drop Chance: +#%", 90.0, null, "Waystone Drop Chance: +125% (augmented)", true)]
    [InlineData("ignited ground", 1.0, null, "Area has patches of Ignited Ground", false)]
    [InlineData("ignited ground", null, null, "Area has patches of Ignited Ground", true)]
    public void should_need_the_words_and_the_number(string text, double? min, double? max, string line, bool expected) =>
        new WaystoneRule(Guid.NewGuid(), WaystoneWish.Avoid, WaystoneLine.Read(text).Pattern, min, max, string.Empty, DateTimeOffset.UnixEpoch).Covers(WaystoneLine.Read(line)).ShouldEqual(expected);
}
