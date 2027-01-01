using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ExileAlmanac.Builds.Follow;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Builds;

public static partial class PobCode
{
    const int MaximumStages = 32;
    const int MaximumTitleLength = 1000;
    // Leave room for event metadata and serialization differences below the restore reader's 2 MiB line limit.
    const int MaximumGuideBytes = 512 * 1024;

    /// <summary>Reads every allocated tree and its sets, without changing the active snapshot returned by Read.</summary>
    /// <param name="code">The pasted code. Links are not fetched.</param>
    /// <returns>The guide or a refusal.</returns>
    public static GuideReading ReadGuide(string? code) => ReadCode(code, GuideFrom, RefuseGuide);

    static GuideReading RefuseGuide(string problem) => new(null, problem);

    static GuideReading GuideFrom(XElement root)
    {
        var reading = From(root);
        if (reading.Build is not { } build)
            return RefuseGuide(reading.Problem);

        var specs = (root.Element("Tree")?.Elements("Spec") ?? []).Where(spec => Ids(spec).Any()).ToArray();
        if (specs.Length == 0)
            return RefuseGuide("This guide has no tree with allocated passives. Allocate passives in Path of Building and generate the code again.");

        var skills = Sets(root.Element("Skills"), "SkillSet", "Skill");
        var items = Sets(root.Element("Items"), "ItemSet", "Slot");
        var shown = specs.Take(MaximumStages).ToArray();
        if (skills.Length > MaximumParts || items.Length > MaximumParts ||
            shown.Concat(skills).Concat(items).Any(set => Title(set).Length > MaximumTitleLength))
            return RefuseGuide(TooLarge);

        var raw = ItemTexts(root.Element("Items"));
        var parsed = new Dictionary<int, ItemText?>();
        var gemGroups = skills.Select(GroupsIn).ToArray();
        var itemSlots = items.Select(set => Slots(set, null).ToArray()).ToArray();
        var treeSlots = shown.Select(spec => Slots(null, spec).ToArray()).ToArray();
        var trees = shown.Select(Passives).ToArray();
        if (gemGroups.SelectMany(groups => groups).Sum(group => group.Elements("Gem").Count()) > MaximumParts ||
            itemSlots.Sum(slots => slots.Length) > MaximumParts || treeSlots.Sum(slots => slots.Length) > MaximumParts ||
            trees.Any(passives => passives.Length > MaximumParts))
            return RefuseGuide(TooLarge);

        var gemLinks = new SetLinks(skills);
        var itemLinks = new SetLinks(items);
        var guide = new GuideSheet(build.Level, build.Class, build.Ascendancy,
            [.. shown.Select((spec, index) => Stage(spec, trees[index], gemLinks, itemLinks, ReadItems(raw, treeSlots[index], parsed)))],
            [.. skills.Select((set, index) => new GuideGemSet(Title(set), [.. gemGroups[index].Select(Group).Where(group => group.Gems.Length > 0)]))],
            [.. items.Select((set, index) => ItemSet(set, ReadItems(raw, itemSlots[index], parsed)))],
            Math.Max(0, specs.Length - MaximumStages));
        return JsonSerializer.SerializeToUtf8Bytes(guide).Length <= MaximumGuideBytes ? new(guide, string.Empty) : RefuseGuide(TooLarge);
    }

    static GuideItemSet ItemSet(XElement set, (WornItem[] Equipment, int Unread) read) => new(Title(set), read.Equipment, read.Unread);

    static GuideStage Stage(XElement spec, AllocatedPassive[] passives, SetLinks skills, SetLinks items, (WornItem[] Equipment, int Unread) jewels)
    {
        var (gems, gear) = Tags(spec).DefaultIfEmpty(string.Empty)
            .Select(tag => (Gems: skills.Pair(Title(spec), tag), Gear: items.Pair(Title(spec), tag)))
            .MaxBy(pair => (pair.Gems is null ? 0 : 1) + (pair.Gear is null ? 0 : 1));
        return new(Title(spec), Text(spec, "treeVersion"), passives, gems, gear, jewels.Equipment, jewels.Unread);
    }

    static XElement[] Sets(XElement? tab, string kind, string entry) => tab?.Elements(kind).ToArray() switch
    {
        { Length: > 0 } sets => sets,
        _ when tab?.Element(entry) is not null => [tab],
        _ => []
    };

    static string Title(XElement set) => set.Attribute("title")?.Value ?? "Default";

    // PathOfBuildingCommunity/PathOfBuilding-PoE2, src/Modules/Build.lua, SyncLoadouts:
    // a single set is shared, otherwise link by brace identifiers or by exact title. Retain trees
    // without a full loadout; choose one shared tag for both tabs, preferring complete pairs.
    sealed class SetLinks
    {
        readonly int _count;
        readonly Dictionary<string, int> _titles = new(StringComparer.Ordinal);
        readonly Dictionary<string, int> _tags = new(StringComparer.Ordinal);

        internal SetLinks(XElement[] sets)
        {
            _count = sets.Length;
            foreach (var (index, set) in sets.Index())
            {
                var tags = Tags(set);
                if (tags.Length == 0)
                    _titles.TryAdd(Title(set), index);
                foreach (var tag in tags)
                    _tags[tag] = index;
            }
        }

        internal int? Pair(string title, string tag) => _count == 1 ? 0
            : (tag.Length > 0 ? _tags.TryGetValue(tag, out var index) : _titles.TryGetValue(title, out index)) ? index : null;
    }

    static string[] Tags(XElement set) => LoadoutTags().Match(Title(set)).Groups[1].Value.Split(',', StringSplitOptions.RemoveEmptyEntries);

    [GeneratedRegex(@"\{([a-zA-Z0-9,]+)\}")]
    private static partial Regex LoadoutTags();
}
