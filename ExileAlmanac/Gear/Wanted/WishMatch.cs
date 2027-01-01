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

/// <summary>What the copied properties show for the required damage, or no value when it cannot be read.</summary>
public record DamageMatch(WantedDamage Goal, double? Value)
{
    public bool Met => Value >= Goal.Minimum;

    internal static DamageMatch Of(WantedDamage goal, WeaponDamage? damage) => new(goal, (double?)(goal.Kind switch
    {
        DamageKind.Physical => damage?.Physical,
        DamageKind.Elemental => damage?.Elemental,
        DamageKind.Total => damage?.Total,
        _ => null
    }));
}

/// <summary>The result of holding one item against a wish, apart from price.</summary>
public record WishMatch(WishId Id, string Name, string ItemClass, string Character, bool RightClass, bool Unidentified, ModifierMatch[] Modifiers)
{
    public DamageMatch? Damage { get; init; }

    /// <summary>Whether every must-have is met.</summary>
    public bool Meets => RightClass && !Unidentified && Damage is not { Met: false } && Modifiers.All(line => !line.Modifier.Required || line.Met);

    internal static WishMatch Of(WantedItem wish, ItemText item, WaystoneLine[] lines, WeaponDamage? damage)
    {
        var details = wish.Details;
        var rightClass = string.Equals(details.ItemClass, item.Class, StringComparison.OrdinalIgnoreCase);
        var unidentified = item.Lines.Any(ItemReading.IsUnidentified);
        return new(wish.Id, details.Name, details.ItemClass, details.Character, rightClass, unidentified,
            rightClass && !unidentified ? [.. details.Modifiers.Select(modifier => Against(modifier, lines))] : [])
        {
            Damage = rightClass && !unidentified && details.Damage is { } goal ? DamageMatch.Of(goal, damage) : null
        };
    }

    internal static WaystoneLine[] LinesOf(ItemText item) =>
        [.. ItemReading.ReadSection(item.Lines).Select(line => WaystoneLine.Read(line.Text)).Where(line => line.Pattern.Any(char.IsLetter))];

    internal static WaystoneLine[] ModifierLinesOf(ItemText item) =>
        [.. ItemReading.ReadSection(item.Lines).Where(line => line.Kind != ItemLineKind.Property && !ItemReading.IsUnidentified(line.Text))
            .Select(line => WaystoneLine.Read(line.Text)).Where(line => line.Pattern.Any(char.IsLetter))];

    internal static ModifierMatch Against(WantedModifier modifier, WaystoneLine[] lines, bool exact = false)
    {
        // Like a waystone rule, the words may be part of a line, and the minimum refers to its first number.
        var best = lines.Where(line => exact ? string.Equals(line.Pattern, modifier.Words, StringComparison.OrdinalIgnoreCase)
            : line.Pattern.Contains(modifier.Words, StringComparison.OrdinalIgnoreCase))
            .MaxBy(line => line.Value ?? double.NegativeInfinity);
        double? shortBy = modifier.Minimum is { } minimum && best?.Value is { } value ? Math.Max(0, minimum - value) : null;
        return new(modifier, best?.Text ?? string.Empty, best?.Value, shortBy);
    }
}
