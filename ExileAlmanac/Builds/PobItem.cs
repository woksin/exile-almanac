using System.Globalization;
using System.Text.RegularExpressions;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Builds;

/// <summary>
/// Reads the item text Path of Building writes (Item.lua, BuildRaw). It resembles what the game copies, with the
/// program's own bookkeeping in between, so that is taken out and <see cref="ItemText"/> reads the rest.
/// </summary>
static partial class PobItem
{
    const string RuneLabel = "Rune:";

    static readonly string[] _bookkeeping =
    [
        "Base Type Id:", "Unique ID:", "League:", "Unreleased:", "Crafted:", "Prefix:", "Suffix:", "Catalyst:", "CatalystQuality:", "Talisman Tier:", "Cluster Jewel ",
        "Version:", "Variant:", "Base Variant:", "Selected ", "Has Alt Variant", "Allow Duplicate Variants:", "Implicits:", "Item Class:", "Rarity:"
    ];

    static readonly string[] _shown = ["rune", "enchant", "crafted", "fractured", "desecrated"];

    /// <summary>Reads an item.</summary>
    /// <param name="raw">The text in the code.</param>
    /// <returns>The item, or null when it cannot be read.</returns>
    public static ItemText? Read(string raw) => Read(raw, keepClass: false);

    internal static ItemText? Read(string raw, bool keepClass)
    {
        // ItemText accepts no more than this. Checking first keeps a hostile text from being worked on line by line.
        if (raw.Length > ItemText.MaximumLength * 2)
            return null;

        var lines = raw.ReplaceLineEndings("\n").Split('\n').Select(PobCode.Plain).ToArray();
        var start = Array.FindIndex(lines, line => line.StartsWith("Rarity:", StringComparison.Ordinal));
        if (start < 0 || start + 1 >= lines.Length)
            return null;

        var rarity = lines[start]["Rarity:".Length..].Trim().ToUpperInvariant();
        var title = lines[start + 1];
        var untitled = title is "" or "New Item";
        var rest = lines[(start + (untitled ? 2 : 1))..].Where(line => line.Length > 0).ToArray();
        if (rest.Length == 0)
            return null;

        var hasTitle = !untitled && HasTitle(rarity, rest);
        var names = rest[..(hasTitle ? 2 : 1)];
        var modifiers = rest[names.Length..];
        var body = Lines(modifiers).Concat(Runes(modifiers));
        var itemClass = keepClass ? lines.FirstOrDefault(line => line.StartsWith("Item Class:", StringComparison.Ordinal)) : null;
        return ItemText.Parse($"""
            {itemClass}
            Rarity: {CultureInfo.InvariantCulture.TextInfo.ToTitleCase(rarity.ToLowerInvariant())}
            {string.Join('\n', names)}
            --------
            {string.Join('\n', body)}
            """);
    }

    static bool HasTitle(string rarity, string[] lines) =>
        rarity is "RARE" or "UNIQUE" or "RELIC" && lines.Length > 1 && IsBaseName(lines[1]);

    static bool IsBaseName(string line) =>
        char.IsLetter(line[0]) && !line.Contains(": ", StringComparison.Ordinal) && line is not ("Mirrored" or "Sanctified" or "Twice Corrupted" or "Corrupted");

    static IEnumerable<string> Lines(string[] lines)
    {
        // An item from the program's own database lists the lines of every variant. Only those of the selected one are on it.
        var variants = Selected(lines, "Variant", "Alt Variant");
        var versions = Selected(lines, "Version");
        var bases = Selected(lines, "Base Variant");
        foreach (var line in lines)
        {
            if (Bookkeeping(line))
                continue;

            var text = line;
            var tags = new Dictionary<string, string>(StringComparer.Ordinal);
            while (Tag().Match(text) is { Success: true } tag)
            {
                tags[tag.Groups[1].Value] = tag.Groups[2].Value;
                text = text[tag.Length..];
            }
            if (text.Length == 0 || tags.ContainsKey("disabled") || Hidden(tags, "variant", variants) || Hidden(tags, "version", versions) || Hidden(tags, "base", bases))
                continue;

            if (text.StartsWith("LevelReq:", StringComparison.Ordinal))
                text = $"Requires: Level {text["LevelReq:".Length..].Trim()}";
            text = PobRoll.Apply(text, tags.GetValueOrDefault("range"), tags.GetValueOrDefault("corruptedRange"));
            // The game marks these the same way.
            yield return string.Concat([text, .. _shown.Where(tags.ContainsKey).Select(tag => $" ({tag})")]);
        }
    }

    static bool Bookkeeping(string line) => line.StartsWith(RuneLabel, StringComparison.Ordinal) ||
        _bookkeeping.Any(label => line.StartsWith(label, StringComparison.Ordinal)) || line.Contains("Stack Size:", StringComparison.Ordinal);

    static IEnumerable<string> Runes(string[] lines) => lines.Where(line => line.StartsWith(RuneLabel, StringComparison.Ordinal))
        .Select(line => line[RuneLabel.Length..].Trim()).Where(name => name.Length > 0 && name != "None")
        .GroupBy(name => name).Select(group => (Name: group.Key, Count: group.Count()))
        .Select(rune => rune.Count > 1 ? string.Create(CultureInfo.InvariantCulture, $"{rune.Count} × {rune.Name}") : rune.Name);

    static HashSet<string> Selected(string[] lines, params string[] names) =>
        [.. lines.Select(line => SelectedLine().Match(line)).Where(match => match.Success && names.Contains(match.Groups[1].Value)).Select(match => match.Groups[2].Value)];

    static bool Hidden(Dictionary<string, string> tags, string tag, HashSet<string> selected) =>
        selected.Count > 0 && tags.TryGetValue(tag, out var ids) && !ids.Split(',').Any(selected.Contains);

    [GeneratedRegex(@"^\{([A-Za-z]+)(?::([^{}]*))?\}")]
    private static partial Regex Tag();

    [GeneratedRegex(@"^Selected (Variant|Alt Variant|Version|Base Variant)(?: (?:Two|Three|Four|Five))?: (\d+)$")]
    private static partial Regex SelectedLine();
}
