using System.Globalization;
using System.Text.RegularExpressions;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Atlas.Drops;

/// <summary>Reads what the player says dropped: a copied item, or a name with an optional number.</summary>
public static partial class FoundItem
{
    /// <summary>The most characters a typed name can have.</summary>
    public const int LongestName = 100;

    /// <summary>Reads a drop.</summary>
    /// <param name="text">A copied item, or text such as "Divine Orb", "3 Divine Orb" or "Divine Orb x3".</param>
    /// <returns>The item, or null when the text names nothing.</returns>
    public static ItemText? Read(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;
        if (text.Contains("Rarity:", StringComparison.Ordinal))
            return ItemText.Parse(text);

        var match = Typed().Match(text.Trim());
        var name = match.Groups["name"].Value;
        var number = match.Groups["before"].Success ? match.Groups["before"] : match.Groups["after"];
        var count = number.Success ? int.Parse(number.Value, CultureInfo.InvariantCulture) : 1;
        return match.Success && count > 0 && name.Length <= LongestName && name.Any(char.IsLetter)
            ? new(string.Empty, string.Empty, name, string.Empty, 0, count, [])
            : null;
    }

    [GeneratedRegex(@"^(?:(?<before>\d{1,6})\s*[x×]?\s+)?(?<name>[^\r\n]+?)(?:\s+[x×]\s*(?<after>\d{1,6}))?$", RegexOptions.ExplicitCapture)]
    private static partial Regex Typed();
}
