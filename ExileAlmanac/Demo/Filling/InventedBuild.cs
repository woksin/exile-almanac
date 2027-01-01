using System.IO.Compression;
using System.Text;
using System.Xml.Linq;

namespace ExileAlmanac.Demo.Filling;

/// <summary>
/// Makes up the build of the second invented character at three points in its life, written the way Path of Building
/// writes a code. The passives are a connected way through the tree the almanac ships, worked out once, so a lower level
/// simply stops earlier on it. No build is copied from anywhere.
/// </summary>
internal static class InventedBuild
{
    internal const string Class = "Sorceress";
    internal const string Ascendancy = "Stormweaver";
    internal const int Versions = 3;

    // The class and ascendancy starts are listed in a code but cost no point.
    internal const int ClassStart = 54447;
    internal const int AscendancyStart = 40721;

    internal static readonly int[] Route =
    [
        44871, 30346, 34006, 15408, 2254, 47307, 36302, 13769, 59636, 14666, 9642, 4748, 17973, 29502, 51184, 517, 61027, 22290, 48821, 5501,
        22314, 51968, 51335, 39037, 57710, 26821, 52548, 64037, 11672, 48030, 62436, 3215, 65393, 2732, 16790, 58115, 52241, 94, 41372, 6715,
        116, 4456, 4776, 14363, 61338, 53975, 33254, 55104, 19125, 40783, 63009, 37593, 46124, 8616, 46819, 3472, 56640, 10398, 36746, 40691,
        25893, 51169, 43576, 7971, 1468, 14324, 14543, 5314, 29391, 29800, 49512, 21560, 35387, 23907, 44405, 60878, 10079, 4017, 12918, 26447,
        15885, 11679, 7424, 1823, 36994, 27491, 25363, 34531, 9426, 57397, 28195, 51194, 24060, 3091, 8782, 34058, 59376, 1543, 14096, 44293
    ];

    // Two short branches off the start of the route: the first was taken early and given up for the second.
    internal static readonly int[] GivenUp = [22821, 3823];
    internal static readonly int[] TakenInstead = [45522, 64046];

    static readonly int[] _ascendancyRoute = [64789, 8867, 44484, 42522];

    static readonly (string Slot, string Text)[] _items =
    [
        ("Weapon 1", "Rarity: RARE\nGale Barb\nAttuned Wand\nItem Level: 62\nImplicits: 0\n+2 to Level of all Lightning Spell Skills\n18% increased Cast Speed"),
        ("Helmet", "Rarity: RARE\nPale Crest\nHallowed Crown\nItem Level: 64\nImplicits: 0\n+74 to maximum Energy Shield\n+24% to Cold Resistance"),
        ("Body Armour", "Rarity: RARE\nRime Shroud\nVile Robe\nItem Level: 65\nImplicits: 0\n+118 to maximum Energy Shield\n+29% to Fire Resistance"),
        ("Boots", "Rarity: RARE\nFleet Stride\nSandsworn Sandals\nItem Level: 63\nImplicits: 0\n25% increased Movement Speed\n+22% to Lightning Resistance")
    ];

    // Skill, then its supports.
    static readonly string[][] _gems =
    [
        ["Spark", "Pierce", "Considered Casting"],
        ["Orb of Storms", "Chain"],
        ["Frost Bomb"],
        ["Lightning Warp"]
    ];

    /// <summary>The passives of a version, without the starts. Never more than one for each level after the first.</summary>
    internal static int[] Passives(int version, int level)
    {
        var branch = version == Versions ? TakenInstead : GivenUp;
        return [.. Route.Take(level - 1 - branch.Length), .. branch];
    }

    internal static int[] Ascended(int version) => _ascendancyRoute[..(version == 1 ? 2 : 4)];

    internal static string GuideCode(int reached)
    {
        var final = Math.Min(100, reached + 8);
        var guide = Sheet(Versions, final);
        var tree = guide.Element("Tree")!;
        tree.Element("Spec")!.SetAttributeValue("title", "Into the maps");
        var early = Sheet(2, Math.Min(52, reached)).Element("Tree")!.Element("Spec")!;
        early.SetAttributeValue("title", "Through the campaign");
        tree.AddFirst(early);
        tree.SetAttributeValue("activeSpec", 2);
        return Pack(guide);
    }

    internal static string Code(int version, int level) => Pack(Sheet(version, level));

    static XElement Sheet(int version, int level)
    {
        var nodes = (int[])[ClassStart, AscendancyStart, .. Passives(version, level), .. Ascended(version)];
        var gems = _gems.Take(version + 1).Select(group => new XElement("Skill", new XAttribute("enabled", "true"), group.Select((name, at) => new XElement(
            "Gem",
            new XAttribute("nameSpec", name),
            new XAttribute("level", 4 + (version * 4)),
            new XAttribute("gemId", $"Metadata/Items/Gem/{(at == 0 ? "SkillGem" : "SupportGem")}{name.Replace(" ", string.Empty).Replace("of", "Of")}")))));
        return new XElement(
            "PathOfBuilding2",
            new XElement(
                "Build",
                new XAttribute("level", level),
                new XAttribute("className", Class),
                new XAttribute("ascendClassName", Ascendancy),
                new XAttribute("mainSocketGroup", 1),
                Stats(version).Select(stat => new XElement("PlayerStat", new XAttribute("stat", stat.Name), new XAttribute("value", stat.Value)))),
            new XElement("Tree", new XAttribute("activeSpec", 1), new XElement("Spec", new XAttribute("treeVersion", "1_0"), new XAttribute("nodes", string.Join(',', nodes)))),
            new XElement("Skills", gems),
            new XElement(
                "Items",
                _items.Take(version + 1).Select((item, at) => new XElement("Item", new XAttribute("id", at + 1), item.Text)),
                new XElement("ItemSet", new XAttribute("id", 1), _items.Take(version + 1).Select((item, at) => new XElement("Slot", new XAttribute("name", item.Slot), new XAttribute("itemId", at + 1))))));

    }

    static string Pack(XElement xml)
    {
        using var packed = new MemoryStream();
        using (var zip = new ZLibStream(packed, CompressionLevel.SmallestSize, true))
            zip.Write(Encoding.UTF8.GetBytes(xml.ToString()));
        return Convert.ToBase64String(packed.ToArray()).Replace('+', '-').Replace('/', '_');
    }

    static (string Name, double Value)[] Stats(int version)
    {
        double[] values = version switch
        {
            1 => [2100, 620, 900, 410, 58, 44, 31],
            2 => [9800, 1050, 2300, 640, 70, 62, 55],
            _ => [17400, 1180, 3400, 780, 75, 75, 68]
        };
        string[] names = ["TotalDPS", "Life", "EnergyShield", "Mana", "FireResist", "ColdResist", "LightningResist"];
        return [.. names.Zip(values)];
    }
}
