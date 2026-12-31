using System.Collections.Frozen;
using System.Text.RegularExpressions;

namespace ExileAlmanac.Gear.Reading;

/// <summary>A number that is added up over everything a character wears.</summary>
public enum GearStat
{
    Unknown = 0,
    FireResistance = 1,
    ColdResistance = 2,
    LightningResistance = 3,
    ChaosResistance = 4,
    MaximumFireResistance = 5,
    MaximumColdResistance = 6,
    MaximumLightningResistance = 7,
    MaximumChaosResistance = 8,
    Life = 9,
    Mana = 10,
    EnergyShield = 11,
    Strength = 12,
    Dexterity = 13,
    Intelligence = 14,
    MovementSpeed = 15
}

/// <summary>How much of a stat there is.</summary>
/// <param name="Stat">The stat.</param>
/// <param name="Value">How much.</param>
public record StatTotal(GearStat Stat, double Value);

/// <summary>
/// Adds up stats from item text. Only lines that always apply count, so "while on low life" or "per charge" is left out,
/// and so are percentage increases, because what they increase is not on the item.
/// </summary>
public static partial class ItemStats
{
    static readonly GearStat[] _elements = [GearStat.FireResistance, GearStat.ColdResistance, GearStat.LightningResistance];
    static readonly GearStat[] _maximumElements = [GearStat.MaximumFireResistance, GearStat.MaximumColdResistance, GearStat.MaximumLightningResistance];

    // The wording comes from the modifier texts in the game's own data, as RePoE exports them.
    static readonly FrozenDictionary<string, GearStat[]> _percentages = new Dictionary<string, GearStat[]>
    {
        ["Fire Resistance"] = [GearStat.FireResistance],
        ["Cold Resistance"] = [GearStat.ColdResistance],
        ["Lightning Resistance"] = [GearStat.LightningResistance],
        ["Chaos Resistance"] = [GearStat.ChaosResistance],
        ["all Elemental Resistances"] = _elements,
        ["all Resistances"] = [.. _elements, GearStat.ChaosResistance],
        ["Maximum Fire Resistance"] = [GearStat.MaximumFireResistance],
        ["Maximum Cold Resistance"] = [GearStat.MaximumColdResistance],
        ["Maximum Lightning Resistance"] = [GearStat.MaximumLightningResistance],
        ["Maximum Chaos Resistance"] = [GearStat.MaximumChaosResistance],
        ["all Maximum Elemental Resistances"] = _maximumElements,
        ["all Maximum Resistances"] = [.. _maximumElements, GearStat.MaximumChaosResistance]
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    static readonly FrozenDictionary<string, GearStat[]> _amounts = new Dictionary<string, GearStat[]>
    {
        ["maximum Life"] = [GearStat.Life],
        ["maximum Mana"] = [GearStat.Mana],
        ["maximum Energy Shield"] = [GearStat.EnergyShield],
        ["Strength"] = [GearStat.Strength],
        ["Dexterity"] = [GearStat.Dexterity],
        ["Intelligence"] = [GearStat.Intelligence],
        ["all Attributes"] = [GearStat.Strength, GearStat.Dexterity, GearStat.Intelligence]
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    /// <summary>Adds up items.</summary>
    /// <param name="items">The lines of each item.</param>
    /// <returns>Every stat, also those there is nothing of.</returns>
    public static StatTotal[] Of(IEnumerable<ItemLine[]> items)
    {
        var found = items.SelectMany(OfOne).ToLookup(total => total.Stat, total => total.Value);
        return [.. Enum.GetValues<GearStat>().Where(stat => stat != GearStat.Unknown).Select(stat => new StatTotal(stat, found[stat].Sum()))];
    }

    /// <summary>Gets one stat from totals.</summary>
    /// <param name="totals">The totals.</param>
    /// <param name="stat">The stat.</param>
    /// <returns>How much there is of it.</returns>
    public static double Get(this StatTotal[] totals, GearStat stat) => totals.FirstOrDefault(total => total.Stat == stat)?.Value ?? 0;

    static IEnumerable<StatTotal> OfOne(ItemLine[] lines)
    {
        // Armour shows its energy shield as a property, with the item's own modifiers already in it.
        var shield = lines.FirstOrDefault(line => line is { Kind: ItemLineKind.Property, Stat: "Energy Shield: #" });
        if (shield is not null)
            yield return new(GearStat.EnergyShield, shield.Numbers[0]);

        foreach (var line in lines.Where(line => line.Kind != ItemLineKind.Property && line.Numbers.Length == 1))
        {
            foreach (var stat in StatsOf(line.Stat).Where(stat => stat != GearStat.EnergyShield || shield is null))
                yield return new(stat, line.Numbers[0]);
        }
    }

    static GearStat[] StatsOf(string text)
    {
        if (text == "#% increased Movement Speed")
            return [GearStat.MovementSpeed];

        var amount = Amount().Match(text);
        if (!amount.Success)
            return [];

        var known = amount.Groups["percent"].Length > 0 ? _percentages : _amounts;
        var name = amount.Groups["name"].Value;
        if (known.TryGetValue(name, out var stats))
            return stats;

        // "Fire and Chaos Resistances", "Strength and Dexterity".
        var pair = Pair().Match(name);
        var ending = pair.Groups["ending"].Length > 0 ? " Resistance" : string.Empty;
        return pair.Success && known.TryGetValue(pair.Groups["one"].Value + ending, out var one) && known.TryGetValue(pair.Groups["other"].Value + ending, out var other)
            ? [.. one, .. other]
            : [];
    }

    [GeneratedRegex(@"^\+?#(?<percent>%?) to (?<name>.+)$")]
    private static partial Regex Amount();

    [GeneratedRegex(@"^(?<one>\w+) and (?<other>\w+)(?<ending> Resistances?)?$")]
    private static partial Regex Pair();
}
