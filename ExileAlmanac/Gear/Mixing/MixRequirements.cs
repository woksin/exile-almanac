using System.Globalization;
using System.Text.RegularExpressions;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Gear.Mixing;

/// <summary>Requirements in the English item text, not the item's item level.</summary>
internal static partial class MixRequirements
{
    internal static string[] Read(ItemText item) => [.. item.Lines.Where(line => line.StartsWith("Requires:", StringComparison.OrdinalIgnoreCase))];

    internal static bool Fits(string[] lines, int level) => !lines.Any(line =>
        int.TryParse(LevelRequirement().Match(line).Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var required) && required > level);

    internal static bool HasAttributes(string line) => AttributeRequirement().IsMatch(line);

    [GeneratedRegex(@"\bLevel\s+(\d+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LevelRequirement();

    [GeneratedRegex(@"\b(?:Str(?:ength)?|Dex(?:terity)?|Int(?:elligence)?)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AttributeRequirement();
}
