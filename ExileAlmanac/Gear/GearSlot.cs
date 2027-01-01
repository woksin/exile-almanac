using System.Collections.Frozen;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Gear;

/// <summary>A place on a character where an item is worn.</summary>
public enum GearSlot
{
    Unknown = 0,
    MainHand = 1,
    OffHand = 2,
    Helmet = 3,
    BodyArmour = 4,
    Gloves = 5,
    Boots = 6,
    Belt = 7,
    Amulet = 8,
    LeftRing = 9,
    RightRing = 10
}

/// <summary>Which items go where, by the item class the game copies.</summary>
public static class GearSlots
{
    static readonly GearSlot[] _hands = [GearSlot.MainHand, GearSlot.OffHand];

    // The class names come from the game's own data, as RePoE exports them.
    static readonly FrozenDictionary<string, GearSlot[]> _slots = new Dictionary<string, GearSlot[]>
    {
        ["Helmets"] = [GearSlot.Helmet],
        ["Body Armours"] = [GearSlot.BodyArmour],
        ["Gloves"] = [GearSlot.Gloves],
        ["Boots"] = [GearSlot.Boots],
        ["Belts"] = [GearSlot.Belt],
        ["Amulets"] = [GearSlot.Amulet],
        ["Rings"] = [GearSlot.LeftRing, GearSlot.RightRing],
        ["Shields"] = [GearSlot.OffHand],
        ["Tower Shields"] = [GearSlot.OffHand],
        ["Crest Shields"] = [GearSlot.OffHand],
        ["Targes"] = [GearSlot.OffHand],
        ["Bucklers"] = [GearSlot.OffHand],
        ["Foci"] = [GearSlot.OffHand],
        ["Quivers"] = [GearSlot.OffHand],
        ["Claws"] = _hands,
        ["Daggers"] = _hands,
        ["Wands"] = _hands,
        ["Sceptres"] = _hands,
        ["Spears"] = _hands,
        ["Flails"] = _hands,
        ["One Hand Swords"] = _hands,
        ["One Hand Axes"] = _hands,
        ["One Hand Maces"] = _hands,
        ["Two Hand Swords"] = _hands,
        ["Two Hand Axes"] = _hands,
        ["Two Hand Maces"] = _hands,
        ["Bows"] = _hands,
        ["Crossbows"] = _hands,
        ["Staves"] = _hands,
        ["Quarterstaves"] = _hands,
        ["Talismans"] = _hands,
        ["Traps"] = _hands,
        ["Fishing Rods"] = _hands
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets the slots an item can go in.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The slots; none when no slot is known for its class.</returns>
    public static GearSlot[] For(ItemText item) => _slots.GetValueOrDefault(item.Class) ?? [];

    internal static string ClassFor(GearSlot slot) => _slots.FirstOrDefault(pair => pair.Value.Contains(slot)).Key ?? string.Empty;

    /// <summary>Says why an item cannot go in a slot.</summary>
    /// <param name="slot">The slot.</param>
    /// <param name="item">The item.</param>
    /// <returns>The reason, or empty when it can.</returns>
    public static string WhyNot(GearSlot slot, ItemText item) =>
        For(item) is not { Length: > 0 } slots ? $"There is no slot here for {item.Name}, because the almanac does not know its item class as something you wear." :
        slots.Contains(slot) ? string.Empty : $"{item.Name} does not go in that slot.";
}
