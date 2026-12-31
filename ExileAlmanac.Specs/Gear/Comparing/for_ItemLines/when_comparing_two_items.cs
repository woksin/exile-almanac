using ExileAlmanac.Gear.Comparing;
using ExileAlmanac.Gear.Reading;

namespace ExileAlmanac.Specs.Gear.Comparing.for_ItemLines;

public class when_comparing_two_items : Specification
{
    [Theory]
    [InlineData("+30(20-30)% to Fire Resistance", "+12% to Fire Resistance (implicit)", "+30% to Fire Resistance", "+12% to Fire Resistance", -18.0)]
    [InlineData("+30% to Fire Resistance (implicit)|+12% to Fire Resistance", "+40% to Fire Resistance", "+42% to Fire Resistance", "+40% to Fire Resistance", -2.0)]
    [InlineData("+8 to Strength", "Unscathed", "+8 to Strength", "", -8.0)]
    [InlineData("10% increased Movement Speed", "5% reduced Movement Speed", "10% increased Movement Speed", "5% reduced Movement Speed", -15.0)]
    [InlineData("Adds 10 to 20 Fire Damage", "Adds 20 to 30 Fire Damage", "Adds 10 to 20 Fire Damage", "Adds 20 to 30 Fire Damage", 10.0)]
    [InlineData("Physical Damage: 35-72", "Physical Damage: 45-82", "Physical Damage: 35-72", "Physical Damage: 45-82", 10.0)]
    [InlineData("5% chance to gain 3 charges", "6% chance to gain 2 charges", "5% chance to gain 3 charges", "6% chance to gain 2 charges", null)]
    void should_put_the_same_stat_on_one_line(string first, string second, string one, string other, double? difference) =>
        ItemLines.Compare(Read(first), Read(second)).Single(line => line.First == one).ShouldEqual(new ComparedLine(Read(first)[^1].Stat, one, other, difference));

    // The item level is on every item here, so leave it out.
    static ItemLine[] Read(string lines) => [.. ItemReading.Read(Items.Text("Bows", "Oblivion Strike", lines.Split('|'))).Skip(1)];
}
