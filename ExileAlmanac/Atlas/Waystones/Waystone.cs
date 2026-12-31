using System.Globalization;
using System.Text.RegularExpressions;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Atlas.Waystones;

/// <summary>
/// A copied waystone. The text does not say which map it will open. The format follows a sample a player posted for game
/// version 0.5 (github.com/Kvan7/Exiled-Exchange-2/issues/1109); anything not known is kept as a modifier rather than dropped.
/// </summary>
/// <param name="Name">The name, or the base type when it has none.</param>
/// <param name="Rarity">The rarity.</param>
/// <param name="Tier">The tier, or 0 when the text does not say.</param>
/// <param name="Corrupted">Whether it is corrupted.</param>
/// <param name="Unidentified">Whether its modifiers are still hidden.</param>
/// <param name="Properties">The lines with a label, such as the drop chance.</param>
/// <param name="Modifiers">The modifiers.</param>
public partial record Waystone(string Name, string Rarity, int Tier, bool Corrupted, bool Unidentified, WaystoneLine[] Properties, WaystoneLine[] Modifiers)
{
    const string TierLabel = "Waystone Tier:";

    /// <summary>Takes a copied item as a waystone.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The waystone, or null when it is another item.</returns>
    public static Waystone? From(ItemText item)
    {
        var named = TierInName().Match($"{item.Name}\n{item.Base}");
        var labelled = item.Lines.FirstOrDefault(line => line.StartsWith(TierLabel, StringComparison.OrdinalIgnoreCase));
        if (!named.Success && labelled is null && !item.Class.Contains("Waystone", StringComparison.OrdinalIgnoreCase))
            return null;

        WaystoneLine[] lines =
        [
            .. item.Lines
                .Where(line => line != labelled && !Aside().IsMatch(line) && !Is(line, "Corrupted") && !Is(line, "Unidentified"))
                .Select(WaystoneLine.Read)
        ];
        return new(
            item.Name, item.Rarity,
            int.TryParse(named.Success ? named.Groups[1].Value : labelled?[TierLabel.Length..], NumberStyles.Integer, CultureInfo.InvariantCulture, out var tier) ? tier : 0,
            item.Lines.Any(line => Is(line, "Corrupted")), item.Lines.Any(line => Is(line, "Unidentified")),
            [.. lines.Where(line => Property().IsMatch(line.Text))], [.. lines.Where(line => !Property().IsMatch(line.Text))]);
    }

    static bool Is(string line, string word) => line.Equals(word, StringComparison.OrdinalIgnoreCase);

    [GeneratedRegex(@"Waystone \(Tier (\d{1,3})\)", RegexOptions.IgnoreCase)]
    private static partial Regex TierInName();

    // Modifier headings, reminders in brackets and how to use the item.
    [GeneratedRegex(@"^(?:\{.*\}|\(.*\)|Can be used in a Map Device.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex Aside();

    [GeneratedRegex(@"^[\p{L} ]{2,40}: \S")]
    private static partial Regex Property();
}
