using System.Xml.Linq;
using ExileAlmanac.Builds;

namespace ExileAlmanac.Specs.Builds.Follow;

public class when_reading_a_guide : Specification
{
    [Theory]
    [InlineData("Early maps", "Early maps", true, 1)]
    [InlineData("Early maps {a,2}", "Different name {2}", true, 1)]
    [InlineData("Early maps {2}", "Different name", false, 0)]
    [InlineData("Early maps", "Another stage", true, null)]
    void should_pair_each_tree_without_losing_the_other_sets(string title, string setTitle, bool multiple, int? pair)
    {
        var xml = XDocument.Parse(PobExport.Xml);
        var root = xml.Root!;
        var trees = root.Element("Tree")!;
        trees.AddFirst(new XElement("Spec", new XAttribute("title", "Empty")));
        trees.Elements("Spec").Last().SetAttributeValue("title", title);
        foreach (var tab in new[] { root.Element("Items")!, root.Element("Skills")! })
        {
            var sets = tab.Elements().Where(element => element.Name.LocalName.EndsWith("Set", StringComparison.Ordinal)).ToArray();
            sets[0].SetAttributeValue("title", "Other");
            sets[1].SetAttributeValue("title", setTitle);
            if (!multiple)
                sets[0].Remove();
        }
        var guide = PobCode.ReadGuide(PobExport.Code(xml.ToString())).Guide!;

        guide.Stages.Select(stage => stage.Title).ShouldEqual(["Default", title]);
        (guide.Stages[1].GemSet, guide.Stages[1].ItemSet).ShouldEqual((pair, pair));
        guide.GemSets.Length.ShouldEqual(multiple ? 2 : 1);
        guide.ItemSets.Last().Title.ShouldEqual(setTitle);
    }

    [Fact] void should_report_how_many_stages_were_omitted()
    {
        var xml = XDocument.Parse(PobExport.Xml);
        var tree = xml.Root!.Element("Tree")!;
        tree.ReplaceNodes(Enumerable.Range(0, 34).Select(index => new XElement("Spec", new XAttribute("title", $"Stage {index}"), new XAttribute("nodes", "7"))));
        var guide = PobCode.ReadGuide(PobExport.Code(xml.ToString())).Guide!;

        guide.Stages.Length.ShouldEqual(32);
        guide.OmittedStages.ShouldEqual(2);
    }
}
