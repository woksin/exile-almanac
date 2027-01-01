using System.Globalization;
using System.Text.RegularExpressions;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Gear.Reading;

/// <summary>Attack damage per second from a weapon's copied properties, before any character effects.</summary>
public record WeaponDamage(decimal Physical, decimal Fire, decimal Cold, decimal Lightning, decimal OtherElemental, decimal Chaos, decimal? CriticalChance, decimal? PhysicalAtTwentyQuality)
{
    public decimal Elemental => Fire + Cold + Lightning + OtherElemental;

    public decimal Total => Physical + Elemental + Chaos;
}

/// <summary>The weapon damage and separate defences visible in the copied item.</summary>
public partial record ItemNumbers(WeaponDamage? Damage, int? Armour, int? Evasion, int? EnergyShield)
{
    /// <summary>Reads numbers from the properties, never from modifiers that are already in those properties.</summary>
    public static ItemNumbers? Of(ItemText? item)
    {
        if (item is null || item.Lines.Any(ItemReading.IsUnidentified))
            return null;
        var armour = Defence(item, "Armour");
        var evasion = Defence(item, "Evasion Rating") ?? Defence(item, "Evasion");
        var shield = Defence(item, "Energy Shield");
        var damage = ReadDamage(item);
        return damage is null && armour is null && evasion is null && shield is null ? null : new(damage, armour, evasion, shield);
    }

    static WeaponDamage? ReadDamage(ItemText item)
    {
        if (Scalar(Property(item, "Attacks per Second")) is not { } rate || rate <= 0)
            return null;

        var ranges = ReadDamageRanges(item);
        if (ranges is null || ranges.Length == 0)
            return null;

        decimal Dps(string kind) => ranges.Where(range => range.Kind == kind).Sum(range => range.Average) * rate;
        var physical = Dps("physical");
        var crit = Scalar(Property(item, "Critical Hit Chance")) ?? Scalar(Property(item, "Critical Strike Chance"));
        return new(physical, Dps("fire"), Dps("cold"), Dps("lightning"), Dps("elemental"), Dps("chaos"), crit,
            ranges.Any(range => range.Kind == "physical") ? AtTwentyQuality(item, physical) : null);
    }

    static DamageRangeValue[]? ReadDamageRanges(ItemText item)
    {
        var combined = Ranges(Property(item, "Elemental Damage"), "elemental");
        if (combined is null)
            return null;

        var ranges = new List<DamageRangeValue>(combined);
        foreach (var (property, kind) in _damageProperties)
        {
            // A combined property can repeat separate lines. If it has unlabelled ranges, don't count separate lines on top.
            if (kind is not ("physical" or "chaos") && combined.Any(range => range.Kind == kind || range.Kind == "elemental"))
                continue;
            if (Ranges(Property(item, property), kind) is not { } source)
                return null;
            ranges.AddRange(source);
        }
        return [.. ranges];
    }

    static decimal? AtTwentyQuality(ItemText item, decimal physicalDps)
    {
        // Path of Building PoE2 src/Classes/Item.lua (BuildModList): ordinary quality multiplies local physical damage.
        // The copied bounds are rounded already, so reversing that multiplier gives an estimate, not exact fresh bounds.
        if (item.Lines.Any(line => line is "Corrupted" or "Mirrored" ||
            line.Contains("quality", StringComparison.OrdinalIgnoreCase) && !line.StartsWith("Quality:", StringComparison.Ordinal)))
            return null;
        var property = Property(item, "Quality");
        var quality = property is null ? 0 : Scalar(property);
        return quality is >= 0 and < 20 ? physicalDps * 120 / (100 + quality.Value) : null;
    }

    static string? Property(ItemText item, string label) =>
        item.Lines.FirstOrDefault(line => line.StartsWith(label + ": ", StringComparison.Ordinal))?[(label.Length + 2)..];

    static int? Defence(ItemText item, string label) =>
        Property(item, label) is { } value && DefenceValue().Match(value) is { Success: true } match ? Whole(match.Groups[1].Value) : null;

    static decimal? Scalar(string? value) =>
        value is not null && ScalarValue().Match(value) is { Success: true } match &&
        decimal.TryParse(match.Groups[1].Value.Replace(',', '.'), CultureInfo.InvariantCulture, out var parsed) && parsed <= int.MaxValue ? parsed : null;

    static DamageRangeValue[]? Ranges(string? value, string kind)
    {
        if (value is null)
            return [];
        var ranges = new List<DamageRangeValue>();
        foreach (var part in RangeSeparator().Split(value))
        {
            var match = DamageRange().Match(part);
            if (!match.Success || Whole(match.Groups[1].Value) is not { } minimum || Whole(match.Groups[2].Value) is not { } maximum || minimum > maximum)
                return null;
            var label = match.Groups[3].Value;
            if (kind != "elemental" && label.Length > 0 && label != kind)
                return null;
            ranges.Add(new(label.Length == 0 ? kind : label, (minimum + (decimal)maximum) / 2));
        }
        return [.. ranges];
    }

    static int? Whole(string value) => int.TryParse(GroupSeparator().Replace(value, string.Empty), CultureInfo.InvariantCulture, out var parsed) ? parsed : null;

    static readonly (string Property, string Kind)[] _damageProperties =
    [
        ("Physical Damage", "physical"), ("Chaos Damage", "chaos"), ("Fire Damage", "fire"), ("Cold Damage", "cold"), ("Lightning Damage", "lightning")
    ];

    readonly record struct DamageRangeValue(string Kind, decimal Average);

    const string Group = "[.,'’ \\u00a0\\u202f]";
    const string Integer = "[0-9]+(?:" + Group + "[0-9]{3})*";

    // Clipboard examples: Exiled-Exchange-2 renderer/specs/Parser/items.ts and
    // Path of Building PoE2 spec/System/TestItemParse_spec.lua (including parenthesised element names).
    [GeneratedRegex(@",\s+")]
    private static partial Regex RangeSeparator();

    [GeneratedRegex("^(" + Integer + ")-(" + Integer + @")(?: \(augmented\))?(?: \((fire|cold|lightning)\))?(?: \(augmented\))?$")]
    private static partial Regex DamageRange();

    [GeneratedRegex("^(" + Integer + @")(?: \(augmented\))?$")]
    private static partial Regex DefenceValue();

    [GeneratedRegex(@"^\+?([0-9]+(?:[.,][0-9]+)?)%?(?: \(augmented\))?$")]
    private static partial Regex ScalarValue();

    [GeneratedRegex(Group)]
    private static partial Regex GroupSeparator();
}
