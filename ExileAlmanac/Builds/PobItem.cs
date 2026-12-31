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
    static readonly string[] _bookkeeping =
    [
        "Base Type Id:", "Unique ID:", "League:", "Unreleased:", "Crafted:", "Prefix:", "Suffix:", "Catalyst:", "CatalystQuality:", "Talisman Tier:", "Cluster Jewel ",
        "Version:", "Variant:", "Base Variant:", "Selected ", "Has Alt Variant", "Allow Duplicate Variants:", "Implicits:", "Item Class:", "Rarity:", "Rune: None"
    ];

    static readonly string[] _shown = ["rune", "enchant", "crafted", "fractured", "desecrated"];

    /// <summary>Reads an item.</summary>
    /// <param name="raw">The text in the code.</param>
    /// <returns>The item, or null when it cannot be read.</returns>
    public static ItemText? Read(string raw)
    {
        // ItemText accepts no more than this. Checking first keeps a hostile text from being worked on line by line.
        if (raw.Length > ItemText.MaximumLength * 2)
            return null;

        string[] lines = [.. raw.ReplaceLineEndings("\n").Split('\n').Select(PobCode.Plain).Where(line => line.Length > 0)];
        var start = Array.FindIndex(lines, line => line.StartsWith("Rarity:", StringComparison.Ordinal));
        if (start < 0 || start + 1 >= lines.Length)
            return null;

        // Only these have a name of their own above the base type.
        var rarity = lines[start]["Rarity:".Length..].Trim().ToUpperInvariant();
        var named = rarity is "RARE" or "UNIQUE" or "RELIC" && start + 2 < lines.Length && !lines[start + 2].Contains(": ", StringComparison.Ordinal);
        var names = lines[(start + 1)..(start + (named ? 3 : 2))];
        var rest = lines[(start + 1 + names.Length)..];
        var body = Lines(rest).ToArray();
        return ItemText.Parse($"""
            Rarity: {CultureInfo.InvariantCulture.TextInfo.ToTitleCase(rarity.ToLowerInvariant())}
            {string.Join('\n', names)}
            --------
            {string.Join('\n', body)}
            """);
    }

    static IEnumerable<string> Lines(string[] lines)
    {
        // An item from the program's own database lists the lines of every variant. Only those of the selected one are on it.
        var variants = Selected(lines, "Variant", "Alt Variant");
        var versions = Selected(lines, "Version");
        var bases = Selected(lines, "Base Variant");
        foreach (var line in lines)
        {
            if (_bookkeeping.Any(label => line.StartsWith(label, StringComparison.Ordinal)) || line.Contains("Stack Size:", StringComparison.Ordinal))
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
            // The program keeps "(40-60)% ..." and how far into that range the roll is. Show both; its rounding is its own.
            if (text.Contains('(', StringComparison.Ordinal) && double.TryParse(tags.GetValueOrDefault("range"), NumberStyles.Float, CultureInfo.InvariantCulture, out var roll) && roll is >= 0 and <= 1)
                text += string.Create(CultureInfo.InvariantCulture, $" (roll at {roll * 100:0}%)");
            // The game marks these the same way.
            yield return string.Concat([text, .. _shown.Where(tags.ContainsKey).Select(tag => $" ({tag})")]);
        }
    }

    static HashSet<string> Selected(string[] lines, params string[] names) =>
        [.. lines.Select(line => SelectedLine().Match(line)).Where(match => match.Success && names.Contains(match.Groups[1].Value)).Select(match => match.Groups[2].Value)];

    static bool Hidden(Dictionary<string, string> tags, string tag, HashSet<string> selected) =>
        selected.Count > 0 && tags.TryGetValue(tag, out var ids) && !ids.Split(',').Any(selected.Contains);

    [GeneratedRegex(@"^\{([A-Za-z]+)(?::([^{}]*))?\}")]
    private static partial Regex Tag();

    [GeneratedRegex(@"^Selected (Variant|Alt Variant|Version|Base Variant)(?: (?:Two|Three|Four|Five))?: (\d+)$")]
    private static partial Regex SelectedLine();
}
