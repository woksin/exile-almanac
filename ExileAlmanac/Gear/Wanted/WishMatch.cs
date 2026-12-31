using ExileAlmanac.Atlas.Waystones;
using ExileAlmanac.Gear.Reading;
using ExileAlmanac.Gear.Wanted.Listing;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Gear.Wanted;

/// <summary>What a visible copied line gives, and how far below the minimum it comes.</summary>
public record ModifierMatch(WantedModifier Modifier, string Line, double? Value, double? ShortBy)
{
    /// <summary>Whether a line gives what was asked for.</summary>
    public bool Met => Line.Length > 0 && (Modifier.Minimum is null || ShortBy == 0);
}

/// <summary>The result of holding one item against a wish, apart from price.</summary>
public record WishMatch(WishId Id, string Name, string ItemClass, string Character, bool RightClass, bool Unidentified, ModifierMatch[] Modifiers)
{
    /// <summary>Whether every must-have is met.</summary>
    public bool Meets => RightClass && !Unidentified && Modifiers.All(line => !line.Modifier.Required || line.Met);

    internal static WishMatch Of(WantedItem wish, ItemText item, WaystoneLine[] lines)
    {
        var details = wish.Details;
        var rightClass = string.Equals(details.ItemClass, item.Class, StringComparison.OrdinalIgnoreCase);
        var unidentified = item.Lines.Any(ItemReading.IsUnidentified);
        return new(wish.Id, details.Name, details.ItemClass, details.Character, rightClass, unidentified,
            rightClass && !unidentified ? [.. details.Modifiers.Select(modifier => Against(modifier, lines))] : []);
    }

    internal static WaystoneLine[] LinesOf(ItemText item) =>
        [.. ItemReading.ReadSection(item.Lines).Select(line => WaystoneLine.Read(line.Text)).Where(line => line.Pattern.Any(char.IsLetter))];

    static ModifierMatch Against(WantedModifier modifier, WaystoneLine[] lines)
    {
        // Like a waystone rule, the words may be part of a line, and the minimum refers to its first number.
        var best = lines.Where(line => line.Pattern.Contains(modifier.Words, StringComparison.OrdinalIgnoreCase))
            .MaxBy(line => line.Value ?? double.NegativeInfinity);
        double? shortBy = modifier.Minimum is { } minimum && best?.Value is { } value ? Math.Max(0, minimum - value) : null;
        return new(modifier, best?.Text ?? string.Empty, best?.Value, shortBy);
    }
}
