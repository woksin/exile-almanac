using ExileAlmanac.Gear.Reading;

namespace ExileAlmanac.Specs.Gear.Reading.for_ItemStats;

public class when_adding_up_lines : Specification
{
    [Theory]
    [InlineData("+30% to Fire Resistance", "FireResistance 30")]
    [InlineData("+30% to Fire Resistance (implicit)|+12% to Fire Resistance", "FireResistance 42")]
    [InlineData("-10% to Cold Resistance", "ColdResistance -10")]
    [InlineData("+17(13-17)% to Fire and Chaos Resistances", "FireResistance 17, ChaosResistance 17")]
    [InlineData("+8% to all Elemental Resistances", "FireResistance 8, ColdResistance 8, LightningResistance 8")]
    [InlineData("+5% to Maximum Lightning Resistance", "MaximumLightningResistance 5")]
    [InlineData("+6 to Strength and Dexterity|+4 to all Attributes", "Strength 10, Dexterity 10, Intelligence 4")]
    [InlineData("+161(150-174) to maximum Life|+20 to maximum Mana", "Life 161, Mana 20")]
    [InlineData("Energy Shield: 58 (augmented)|+20 to maximum Energy Shield", "EnergyShield 58")]
    [InlineData("+20 to maximum Energy Shield", "EnergyShield 20")]
    [InlineData("25% increased Movement Speed", "MovementSpeed 25")]
    [InlineData("10% reduced Movement Speed", "MovementSpeed -10")]
    [InlineData("10% increased Movement Speed when on Low Life|5% increased maximum Life|+2 to Level of all Cold Skills|+10% to Chaos Resistance during any Flask Effect", "")]
    void should_count_only_what_always_applies(string lines, string expected) =>
        string.Join(", ", ItemStats.Of([ItemReading.Read(Items.Text("Rings", "Rune Loop", lines.Split('|')))]).Where(total => total.Value != 0)
            .Select(total => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{total.Stat} {total.Value}"))).ShouldEqual(expected);
}
