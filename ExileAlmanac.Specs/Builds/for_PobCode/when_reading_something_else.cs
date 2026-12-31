using ExileAlmanac.Builds;

namespace ExileAlmanac.Specs.Builds.for_PobCode;

public class when_reading_something_else : Specification
{
    const string Entity = "<!DOCTYPE PathOfBuilding2 [<!ENTITY a SYSTEM \"file:///etc/hosts\">]>";

    public static TheoryData<string, string> Refused => new()
    {
        { "nothing", " " },
        { "a link", "https://example.com/abc123" },
        { "a link without a scheme", "example.com/abc123" },
        { "other text", "hello" },
        { "a code cut off", PobExport.Code()[..400] },
        { "the first game", PobExport.Code("<PathOfBuilding><Build level=\"1\" className=\"Witch\"/></PathOfBuilding>") },
        { "a document type", PobExport.Code(Entity + "<PathOfBuilding2><Build level=\"1\" className=\"Witch\"/><Notes>&a;</Notes></PathOfBuilding2>") },
        { "a level outside the game", PobExport.Code(PobExport.Xml.Replace("level=\"72\"", "level=\"720\"")) },
        { "too long a code", new string('A', PobCode.MaximumLength + 1) },
        { "a small code that unpacks to a lot", PobExport.Code(PobExport.Xml + new string(' ', PobCode.MaximumUnpackedBytes)) },
        { "deep nesting", PobExport.Code(PobExport.Xml.Replace("<Notes>", "<Notes>" + string.Concat(Enumerable.Repeat("<a>", 5000)) + string.Concat(Enumerable.Repeat("</a>", 5000)))) },
        { "too many parts", PobExport.Code(PobExport.Xml.Replace("nodes=\"30,10,20\"", $"nodes=\"{string.Join(',', Enumerable.Range(1, 5000))}\"")) }
    };

    [Theory, MemberData(nameof(Refused))]
    public void should_refuse_it_with_a_reason(string what, string code)
    {
        var reading = PobCode.Read(code);
        (what, reading.Build is null, reading.Problem.Length > 0).ShouldEqual((what, true, true));
    }
}
