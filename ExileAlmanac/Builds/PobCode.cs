using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Builds;

/// <summary>What came of reading a pasted code.</summary>
/// <param name="Build">The build, or null when the code was refused.</param>
/// <param name="Problem">Why it was refused, or empty.</param>
public record PobReading(BuildSheet? Build, string Problem);

/// <summary>
/// Reads the code Path of Building 2 makes under Import/Export Build: XML, packed and written as url-safe base64.
/// The format follows the program's MIT licensed source, https://github.com/PathOfBuildingCommunity/PathOfBuilding-PoE2:
/// ImportTab.lua (the code), Build.lua, SkillsTab.lua, ItemsTab.lua, PassiveSpec.lua and NotesTab.lua (the sections).
/// A code can come from anyone, so everything about its size and shape is bounded here.
/// </summary>
public static partial class PobCode
{
    /// <summary>The longest code accepted, in characters.</summary>
    public const int MaximumLength = 300_000;

    internal const int MaximumUnpackedBytes = 8 * 1024 * 1024;
    const int MaximumDepth = 24;
    const int MaximumElements = 100_000;
    const int MaximumParts = 1000;
    const int MaximumNotes = 20_000;
    const int MaximumName = 120;

    const string Damaged = "This is not a complete Path of Building code. In Path of Building, open Import/Export Build, press Generate, then Copy, and paste all of it here.";
    const string TooLarge = "This build is larger than the almanac reads. Remove the loadouts you do not use from a copy in Path of Building, and generate the code again.";

    /// <summary>Reads a pasted code.</summary>
    /// <param name="code">The pasted text.</param>
    /// <returns>The build, or why the text was refused.</returns>
    public static PobReading Read(string? code) => ReadCode(code, From, Refuse);

    static T ReadCode<T>(string? code, Func<XElement, T> read, Func<string, T> refuse)
    {
        if (string.IsNullOrWhiteSpace(code))
            return refuse("Paste a code from Path of Building.");
        if (code.Length > MaximumLength)
            return refuse(TooLarge);

        var text = Tidy(code);
        if (Link().IsMatch(text))
            return refuse("This is a link. The almanac does not visit build sites, so paste the code itself: in Path of Building, open Import/Export Build, press Generate, then Copy.");
        if (Unpack(text, out var tooLarge) is not { } xml)
            return refuse(tooLarge ? TooLarge : Damaged);

        try
        {
            return IsBounded(xml) ? read(Load(xml)) : refuse(TooLarge);
        }
        catch (XmlException)
        {
            return refuse(Damaged);
        }
    }

    /// <summary>Takes the whitespace out of a code, which mail and chat programs add.</summary>
    /// <param name="code">The pasted text.</param>
    /// <returns>The code on one line.</returns>
    public static string Tidy(string code) => Whitespace().Replace(code, string.Empty);

    static PobReading Refuse(string problem) => new(null, problem);

    static string? Unpack(string text, out bool tooLarge)
    {
        tooLarge = false;
        var plain = text.Replace('-', '+').Replace('_', '/').TrimEnd('=');
        var packed = new byte[(plain.Length / 4 * 3) + 3];
        if (!Convert.TryFromBase64String(plain.PadRight((plain.Length + 3) / 4 * 4, '='), packed, out var length))
            return null;

        // Path of Building packs with zlib, which adds a two byte header (RFC 1950). Codes without it exist too.
        var hasHeader = length > 2 && (packed[0] & 0x0F) == 8 && ((packed[0] << 8) | packed[1]) % 31 == 0;
        var bytes = hasHeader ? Inflate(new ZLibStream(new MemoryStream(packed, 0, length), CompressionMode.Decompress), out tooLarge) : null;
        if (bytes is null && !tooLarge)
            bytes = Inflate(new DeflateStream(new MemoryStream(packed, 0, length), CompressionMode.Decompress), out tooLarge);

        // Notes are written as they were typed, so leave out the characters XML does not allow instead of refusing the build.
        return bytes is null ? null : string.Concat(Encoding.UTF8.GetString(bytes).Where(letter => XmlConvert.IsXmlChar(letter) || char.IsSurrogate(letter))).TrimStart('\uFEFF');
    }

    static byte[]? Inflate(Stream source, out bool tooLarge)
    {
        tooLarge = false;
        using (source)
        {
            using var target = new MemoryStream();
            var buffer = new byte[81920];
            try
            {
                int read;
                while ((read = source.Read(buffer)) > 0)
                {
                    if (target.Length + read > MaximumUnpackedBytes)
                    {
                        tooLarge = true;
                        return null;
                    }
                    target.Write(buffer, 0, read);
                }
            }
            catch (InvalidDataException)
            {
                return null;
            }
            return target.Length == 0 ? null : target.ToArray();
        }
    }

    // Path of Building's XML has no document type, so one is refused, and nothing outside the text is ever fetched.
    static XmlReader Open(string xml) => XmlReader.Create(new StringReader(xml), new()
    {
        DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = MaximumUnpackedBytes, IgnoreComments = true, IgnoreProcessingInstructions = true
    });

    // Walk through once before building a tree of it, so a small text cannot ask for a lot of memory.
    static bool IsBounded(string xml)
    {
        using var reader = Open(xml);
        var elements = 0;
        while (reader.Read())
        {
            if (reader.Depth > MaximumDepth || (reader.NodeType == XmlNodeType.Element && ++elements > MaximumElements))
                return false;
        }
        return true;
    }

    static XElement Load(string xml)
    {
        using var reader = Open(xml);
        return XElement.Load(reader);
    }

    static PobReading From(XElement root)
    {
        if (root.Name.LocalName == "PathOfBuilding")
            return Refuse("This build is for the first Path of Exile. The almanac reads codes from Path of Building for Path of Exile 2.");
        if (root.Name.LocalName != "PathOfBuilding2" || root.Element("Build") is not { } build)
            return Refuse(Damaged);
        var characterClass = Text(build, "className");
        var level = Whole(build, "level") ?? 0;
        if (level is not (>= 1 and <= 100) || characterClass.Length == 0)
            return Refuse("This code does not say which class and level the character has. Generate it again in Path of Building.");

        return ReadSheet(root, build, level, characterClass);
    }

    static PobReading ReadSheet(XElement root, XElement build, int level, string characterClass)
    {
        var spec = Active(root.Element("Tree"), "Spec", "activeSpec", byPosition: true);
        var skills = root.Element("Skills");
        var items = root.Element("Items");
        var worn = Active(items, "ItemSet", "activeItemSet") ?? items;
        var groups = ReadGroups(skills);
        (string Slot, int Id)[] slots = [.. Slots(worn, spec)];
        var passives = Passives(spec);
        XElement[] stats = [.. build.Elements("PlayerStat")];
        if (TooManyParts(groups.Length, slots.Length, passives.Length, stats.Length) || groups.Sum(group => group.Elements("Gem").Count()) > MaximumParts)
            return Refuse(TooLarge);

        var (equipment, unread) = ReadItems(items, slots);
        var gems = groups.Select(Group).ToArray();
        var ascendancy = Text(build, "ascendClassName");
        var main = gems.ElementAtOrDefault((Whole(build, "mainSocketGroup") ?? 1) - 1)?.Skill ?? string.Empty;
        var notes = root.Element("Notes") is { } written ? Clip(Plain(OwnText(written)), MaximumNotes) : string.Empty;
        return new(new(level, characterClass, ascendancy == "None" ? string.Empty : ascendancy, main,
            [.. gems.Where(group => group.Gems.Length > 0)], equipment, unread,
            spec is null ? string.Empty : Text(spec, "treeVersion"), passives, notes,
            [.. stats.Select(Stat).OfType<PobStat>().DistinctBy(stat => stat.Name)]), string.Empty);
    }

    static bool TooManyParts(params int[] counts) => counts.Any(count => count > MaximumParts);

    static XElement[] ReadGroups(XElement? skills)
    {
        return GroupsIn(Active(skills, "SkillSet", "activeSkillSet") ?? skills);
    }

    static XElement[] GroupsIn(XElement? set) => [.. (set?.Elements("Skill") ?? []).Where(skill => Text(skill, "removed") != "true")];

    static Dictionary<int, string> ItemTexts(XElement? items) => (items?.Elements("Item") ?? [])
        .GroupBy(item => Whole(item, "id") ?? 0).ToDictionary(same => same.Key, same => OwnText(same.First()));

    static (WornItem[] Equipment, int Unread) ReadItems(XElement? items, (string Slot, int Id)[] slots) => ReadItems(ItemTexts(items), slots);

    static (WornItem[] Equipment, int Unread) ReadItems(Dictionary<int, string> raw, (string Slot, int Id)[] slots, Dictionary<int, ItemText?>? parsed = null)
    {
        var read = new List<WornItem>();
        var unread = 0;
        foreach (var (slot, id) in slots)
        {
            var hasText = raw.TryGetValue(id, out var text);
            if (parsed is null || !parsed.TryGetValue(id, out var item))
            {
                item = hasText ? PobItem.Read(text!, keepClass: parsed is not null) : null;
                parsed?.Add(id, item);
            }
            if (item is not null)
                read.Add(new(slot, item));
            else if (hasText || parsed is not null)
                unread++;
        }
        return ([.. read], unread);
    }

    // A code can hold several trees, skill sets and item sets. The one that was open is the one the numbers are about.
    static XElement? Active(XElement? parent, string name, string pointer, bool byPosition = false)
    {
        if (parent is null)
            return null;
        XElement[] sets = [.. parent.Elements(name)];
        var active = Whole(parent, pointer) ?? 1;
        return (byPosition ? sets.ElementAtOrDefault(active - 1) : sets.FirstOrDefault(set => Whole(set, "id") == active)) ?? sets.FirstOrDefault();
    }

    static GemGroup Group(XElement skill)
    {
        LinkedGem[] gems = [.. skill.Elements("Gem").Select(Gem).Where(gem => gem.Name.Length > 0)];
        return new((gems.FirstOrDefault(gem => !gem.Support) ?? gems.FirstOrDefault())?.Name ?? string.Empty, Text(skill, "enabled") != "false", gems);
    }

    static LinkedGem Gem(XElement gem)
    {
        var id = Text(gem, "gemId");
        return new(Text(gem, "nameSpec"), Whole(gem, "level") ?? 0, Whole(gem, "quality") ?? 0, Text(gem, "enabled") != "false",
            id.Contains("/SupportGem", StringComparison.Ordinal)) { BaseItemId = id };
    }

    static IEnumerable<(string Slot, int Id)> Slots(XElement? worn, XElement? spec) =>
        (worn?.Elements("Slot") ?? []).Select(slot => (Text(slot, "name"), Whole(slot, "itemId") ?? 0))
            .Concat((spec?.Element("Sockets")?.Elements("Socket") ?? []).Select(socket => ($"Jewel socket {Whole(socket, "nodeId")}", Whole(socket, "itemId") ?? 0)))
            .Where(slot => slot.Item1.Length > 0 && slot.Item2 > 0).DistinctBy(slot => slot.Item1);

    // "nodes" lists every allocated passive. Those that count for one weapon set only are listed once more under WeaponSet1 or WeaponSet2.
    static AllocatedPassive[] Passives(XElement? spec)
    {
        if (spec is null)
            return [];
        var sets = new Dictionary<int, int>();
        foreach (var element in spec.Elements())
        {
            if (WeaponSet().Match(element.Name.LocalName) is { Success: true } match)
            {
                foreach (var id in Ids(element))
                    sets[id] = match.Groups[1].Value[0] - '0';
            }
        }
        return [.. Ids(spec).Distinct().Order().Select(id => new AllocatedPassive(id, sets.GetValueOrDefault(id)))];
    }

    static IEnumerable<int> Ids(XElement element) => (element.Attribute("nodes")?.Value ?? string.Empty).Split(',')
        .Select(part => int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out var id) ? id : 0).Where(id => id > 0);

    // Lua writes endless and undefined numbers as words. There is nothing to compare in them.
    static PobStat? Stat(XElement stat) =>
        Text(stat, "stat") is { Length: > 0 } name && double.TryParse(stat.Attribute("value")?.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && double.IsFinite(value)
            ? new(name, value) : null;

    static string OwnText(XElement element) => string.Concat(element.Nodes().OfType<XText>().Select(text => text.Value));

    static string Text(XElement element, string attribute) => Clip(Plain(element.Attribute(attribute)?.Value ?? string.Empty), MaximumName);

    static int? Whole(XElement element, string attribute) =>
        int.TryParse(element.Attribute(attribute)?.Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number) ? number : null;

    static string Clip(string text, int length) => text.Length > length ? $"{text[..length].TrimEnd()}…" : text;

    /// <summary>Takes out the colour codes Path of Building puts in text, such as <c>^7</c> and <c>^xFF9900</c>.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text as it is read.</returns>
    internal static string Plain(string text) => ColourCode().Replace(text, string.Empty).Trim();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    // Base64 has neither dots nor colons, so an address cannot be a code.
    [GeneratedRegex(@"^([a-z][a-z0-9]*://|[\w-]+(\.[\w-]+)+(/|$))", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Link();

    [GeneratedRegex(@"^WeaponSet([1-9])$")]
    private static partial Regex WeaponSet();

    [GeneratedRegex(@"\^(x[0-9A-Fa-f]{6}|[0-9])")]
    private static partial Regex ColourCode();
}
