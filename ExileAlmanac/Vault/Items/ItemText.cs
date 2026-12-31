using System.Globalization;
using System.Text.RegularExpressions;

namespace ExileAlmanac.Vault.Items;

/// <summary>An item as the game copies it to the clipboard with Ctrl+C.</summary>
/// <param name="Class">The item class.</param>
/// <param name="Rarity">The rarity; currency has the rarity Currency.</param>
/// <param name="Name">The name; for an item without its own name, the base type.</param>
/// <param name="Base">The base type, or empty when the name already is it.</param>
/// <param name="Level">The item level, or 0.</param>
/// <param name="Stack">How many the stack holds; 1 for anything that does not stack.</param>
/// <param name="Lines">The remaining lines worth showing: properties and modifiers.</param>
public partial record ItemText(string Class, string Rarity, string Name, string Base, int Level, int Stack, string[] Lines)
{
    /// <summary>The longest text accepted.</summary>
    public const int MaximumLength = 8000;

    /// <summary>Reads a copied item.</summary>
    /// <param name="text">The clipboard text.</param>
    /// <returns>The item, or null when the text is not a copied item.</returns>
    public static ItemText? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > MaximumLength)
            return null;

        string[][] sections = [.. text.ReplaceLineEndings("\n").Split("\n--------").Select(section =>
            section.Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0 && line.Trim('-').Length > 0).ToArray()).Where(section => section.Length > 0)];
        if (sections.Length == 0)
            return null;

        var head = sections[0];
        var itemClass = Value(head, "Item Class:");
        var rarity = Value(head, "Rarity:");
        string[] names = [.. head.Where(line => !line.StartsWith("Item Class:", StringComparison.Ordinal) && !line.StartsWith("Rarity:", StringComparison.Ordinal))];
        if (rarity.Length == 0 || names.Length == 0)
            return null;

        var lines = sections.Skip(1).SelectMany(section => section).ToArray();
        var stack = StackSize().Match(string.Join('\n', lines));
        return new(
            itemClass, rarity, names[0], names.Length > 1 ? names[^1] : string.Empty,
            int.TryParse(Value(lines, "Item Level:"), CultureInfo.InvariantCulture, out var level) ? level : 0,
            stack.Success && int.TryParse(Digits().Replace(stack.Groups[1].Value, string.Empty), CultureInfo.InvariantCulture, out var count) ? count : 1,
            [.. lines.Where(line => !line.StartsWith("Item Level:", StringComparison.Ordinal) && !line.StartsWith("Stack Size:", StringComparison.Ordinal) && !line.StartsWith("Note:", StringComparison.Ordinal))]);
    }

    /// <summary>Reads several copied items from one text.</summary>
    /// <param name="text">The text, with each item starting at its item class.</param>
    /// <returns>The items that could be read.</returns>
    public static ItemText[] ParseAll(string? text) =>
        string.IsNullOrWhiteSpace(text) ? [] : [.. NextItem().Split(text).Select(Parse).OfType<ItemText>()];

    static string Value(string[] lines, string label) =>
        lines.FirstOrDefault(line => line.StartsWith(label, StringComparison.Ordinal))?[label.Length..].Trim() ?? string.Empty;

    // The game groups thousands with the system's separator, so accept any.
    [GeneratedRegex(@"Stack Size: (\d[\d., '\u00a0\u202f]*)/")]
    private static partial Regex StackSize();

    [GeneratedRegex(@"\D")]
    private static partial Regex Digits();

    [GeneratedRegex(@"(?=^Item Class:)", RegexOptions.Multiline)]
    private static partial Regex NextItem();
}
