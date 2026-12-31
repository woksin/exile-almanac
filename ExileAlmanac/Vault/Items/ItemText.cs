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

        var sections = Sections(text);
        if (sections.Length == 0)
            return null;

        var head = sections[0];
        var itemClass = Value(head, "Item Class:");
        var rarity = Value(head, "Rarity:");
        string[] names = [.. head.Where(line => !line.StartsWith("Item Class:", StringComparison.Ordinal) && !line.StartsWith("Rarity:", StringComparison.Ordinal)
            && !Notice().IsMatch(line))];

        // For an item the character cannot use, the game says so in a sentence first and puts the names in a section of their own.
        var body = 1;
        if (names.Length == 0 && sections.Length > 1 && Notice().IsMatch(head[^1]))
        {
            names = sections[1];
            body = 2;
        }

        if (rarity.Length == 0 || names.Length == 0)
            return null;

        var lines = sections.Skip(body).SelectMany(section => section).ToArray();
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

    /// <summary>Splits a copied item at the game's dividing lines. Every line from the item class on is kept; anything before it is not the item's.</summary>
    /// <param name="text">The clipboard text.</param>
    /// <returns>The lines of each section that has any.</returns>
    public static string[][] Sections(string text) =>
        [.. text[(ItemClass().Match(text) is { Success: true } start ? start.Index : 0)..].ReplaceLineEndings("\n").Split("\n--------").Select(section =>
            section.Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0 && line.Trim('-').Length > 0).ToArray()).Where(section => section.Length > 0)];

    static string Value(string[] lines, string label) =>
        lines.FirstOrDefault(line => line.StartsWith(label, StringComparison.Ordinal))?[label.Length..].Trim() ?? string.Empty;

    // The game groups thousands with the system's separator, so accept any.
    [GeneratedRegex(@"Stack Size: (\d[\d., '\u00a0\u202f]*)/")]
    private static partial Regex StackSize();

    [GeneratedRegex(@"\D")]
    private static partial Regex Digits();

    // A sentence, whatever its words. Item names have no full stop.
    [GeneratedRegex(@"\.(?:\s|$)|^You cannot ")]
    private static partial Regex Notice();

    [GeneratedRegex("^Item Class:", RegexOptions.Multiline)]
    private static partial Regex ItemClass();

    [GeneratedRegex(@"(?=^Item Class:)", RegexOptions.Multiline)]
    private static partial Regex NextItem();
}
