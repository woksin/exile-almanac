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
    static readonly FrozenDictionary<string, GearSlot[]> _slots = new Dictionary<string, GearSlot[]>
    {
        ["Helmets"] = [GearSlot.Helmet],
        ["Body Armours"] = [GearSlot.BodyArmour],
        ["Gloves"] = [GearSlot.Gloves],
        ["Boots"] = [GearSlot.Boots],
        ["Belts"] = [GearSlot.Belt],
        ["Amulets"] = [GearSlot.Amulet],
        ["Rings"] = [GearSlot.LeftRing, GearSlot.RightRing]
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    static readonly FrozenSet<string> _notWorn = new[]
    {
        "Life Flasks", "Mana Flasks", "Charms", "Jewels", "Waystones", "Tablet", "Relics", "Stackable Currency", "Augment", "Omen",
        "Skill Gems", "Support Gems", "Uncut Skill Gems", "Uncut Support Gems", "Uncut Spirit Gems", "Map Fragments", "Pinnacle Keys", "Quest Items"
    }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>Tells whether an item can go in a slot. A class from a newer game version is taken for a weapon.</summary>
    /// <param name="slot">The slot.</param>
    /// <param name="item">The item.</param>
    /// <returns>Whether it fits.</returns>
    public static bool Fits(GearSlot slot, ItemText item) =>
        item.Class.Length == 0 ? item.Rarity != "Currency" :
        _slots.TryGetValue(item.Class, out var slots) ? slots.Contains(slot) :
        slot is GearSlot.MainHand or GearSlot.OffHand && !_notWorn.Contains(item.Class);
}
