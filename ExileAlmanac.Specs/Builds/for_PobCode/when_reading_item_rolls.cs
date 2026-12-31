using ExileAlmanac.Builds;

namespace ExileAlmanac.Specs.Builds.for_PobCode;

public class when_reading_item_rolls : Specification
{
    [Theory]
    [InlineData("+(5-8) to Spirit", "+7 to Spirit")]
    [InlineData("{range:0.25}+(5-9) to Spirit", "+6 to Spirit")]
    [InlineData("{range:0.75}{corruptedRange:1.5}+(4-8) to Spirit", "+11 to Spirit")]
    [InlineData("{corruptedRange:1.5}+7 to Spirit", "+11 to Spirit")]
    [InlineData("(66.7-75)% increased Cast Speed", "70.9% increased Cast Speed")]
    [InlineData("(-8--5)% increased Cast Speed", "7% reduced Cast Speed")]
    [InlineData("+(-8--5) to Spirit", "-7 to Spirit")]
    [InlineData("-(5-8) to Spirit", "-7 to Spirit")]
    [InlineData("{range:0.75}Adds (1-5) to (8-12) Cold Damage", "Adds 4 to 11 Cold Damage")]
    public void should_store_the_resolved_item_line(string line, string resolved)
    {
        var code = PobExport.Code(PobExport.Xml.Replace("{crafted}{range:0.5}+(80-90) to maximum Life", line));
        var reading = PobCode.Read(code);
        reading.Build!.Items[0].Item.Lines[^1].ShouldEqual(resolved);
    }
}
