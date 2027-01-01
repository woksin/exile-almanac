using ExileAlmanac.Gear;
using ExileAlmanac.Gear.Keeping;

namespace ExileAlmanac.Demo.Filling;

/// <summary>An invented item for the notebook.</summary>
/// <param name="Text">The item, as the game copies it.</param>
/// <param name="Slot">Where it is worn, or null when it only lies in the notebook.</param>
/// <param name="WornForDays">How long it has been worn.</param>
/// <param name="Origin">How it was come by.</param>
/// <param name="PaidDivine">What was paid.</param>
/// <param name="Note">The player's note.</param>
internal record InventedGear(string Text, GearSlot? Slot, int WornForDays, ItemOrigin Origin, double PaidDivine, string Note);

/// <summary>An invented sale.</summary>
/// <param name="Text">The item, as the game copies it.</param>
/// <param name="Material">The name of the material when it is a stack, or empty.</param>
/// <param name="Count">How many.</param>
/// <param name="Asking">What is asked in Divine Orbs; for a stack a share of what it is worth.</param>
/// <param name="Got">What it sold for, the same way, or null while it is offered.</param>
internal record InventedSale(string Text, string Material, int Count, double Asking, double? Got);

/// <summary>The invented things in the demo.</summary>
internal static class InventedItems
{
    static readonly string _ring = Rare("Rings", "Doom Whorl", "Sapphire Ring", 81, "+87 to maximum Life", "+38% to Fire Resistance", "19% increased Cast Speed");

    internal static readonly InventedGear[] Gear =
    [
        new(Rare("Helmets", "Pale Crest", "Hallowed Crown", 78, "+98 to Armour", "+28 to maximum Energy Shield", "+38% to Fire Resistance", "+22% to Lightning Resistance"), GearSlot.Helmet, 6, ItemOrigin.Dropped, 0, ""),
        new(Rare("Body Armours", "Rime Shroud", "Vile Robe", 81, "Energy Shield: 280 (augmented)", "--------", "+88 to maximum Energy Shield", "+97 to maximum Life", "+31% to Cold Resistance"), GearSlot.BodyArmour, 4, ItemOrigin.Bought, 4, "Bought the evening the gloves sold"),
        new(Rare("Boots", "Fleet Stride", "Sandsworn Sandals", 80, "30% increased Movement Speed", "+36% to Lightning Resistance", "+17% to Chaos Resistance"), GearSlot.Boots, 3, ItemOrigin.Dropped, 0, "From a corrupted map"),
        new(Rare("Belts", "Storm Cord", "Heavy Belt", 77, "+118 to maximum Life", "+29% to Fire Resistance"), GearSlot.Belt, 5, ItemOrigin.Crafted, 0, ""),
        new(Rare("Rings", "Glyph Loop", "Sapphire Ring", 79, "+28% to Cold Resistance", "+64 to maximum Mana", "+19% to Lightning Resistance"), GearSlot.LeftRing, 6, ItemOrigin.Dropped, 0, ""),
        new(_ring, null, 0, ItemOrigin.Dropped, 0, "Sold it, still miss it"),
        new(Rare("Rings", "Woe Turn", "Amethyst Ring", 82, "+23% to Chaos Resistance", "+41% to Cold Resistance", "+71 to maximum Life"), null, 0, ItemOrigin.Bought, 2.5, "For when the left ring has to go"),
        new(Rare("Belts", "Ash Lash", "Heavy Belt", 80, "+96 to maximum Life", "+34% to Fire Resistance", "+9% to Lightning Resistance"), null, 0, ItemOrigin.Dropped, 0, "Spare belt for the lightning gap"),
        new(Rare("Spears", "Quartz Point", "Jagged Spear", 71, "Quality: +10% (augmented)", "Physical Damage: 60-100 (augmented)", "Cold Damage: 11-19 (cold)",
            "Critical Hit Chance: 6.50%", "Attacks per Second: 1.40", "--------", "Adds 11 to 19 Cold Damage", "+18 to Dexterity"), GearSlot.MainHand, 4, ItemOrigin.Dropped, 0, ""),
        new(Rare("Spears", "Frost Point", "Jagged Spear", 79, "Quality: +10% (augmented)", "Physical Damage: 60-100 (augmented)", "Cold Damage: 32-58 (cold)",
            "Critical Hit Chance: 6.50%", "Attacks per Second: 1.40", "--------", "Adds 32 to 58 Cold Damage", "+27 to Dexterity"), null, 0, ItemOrigin.Dropped, 0, "Compare with Quartz Point")
    ];

    internal static readonly (string Name, int Count)[] Vault =
    [
        ("Divine Orb", 31), ("Exalted Orb", 412), ("Chaos Orb", 96), ("Orb of Annulment", 7), ("Perfect Exalted Orb", 3), ("Omen of Whittling", 2),
        ("Fracturing Orb", 1), ("Greater Exalted Orb", 14), ("Perfect Jeweller's Orb", 2), ("Omen of Sinistral Erasure", 1)
    ];

    internal static readonly InventedSale[] Sales =
    [
        new(_ring, "", 1, 6, 5),
        new(Stack("Omen of Whittling", 2), "Omen of Whittling", 2, 1.05, 1),
        new(Stack("Orb of Annulment", 5), "Orb of Annulment", 5, 1.05, 0.97),
        new(Rare("Amulets", "Raven Locket", "Solar Amulet", 82, "+2 to Level of all Spell Skills", "+51 to Spirit"), "", 1, 24, null),
        new(Rare("Gloves", "Grim Clutch", "Vile Gloves", 79, "+61 to maximum Energy Shield", "+31% to Cold Resistance"), "", 1, 1.5, null)
    ];

    internal static readonly string CraftBase = Rare("Wands", "Gale Barb", "Attuned Wand", 82, "+4 to Level of all Spell Skills");

    internal static readonly (string Name, int Count, string Note)[] CraftMaterials =
        [("Perfect Exalted Orb", 2, "Hoping for cast speed"), ("Omen of Whittling", 1, "Keep the two good ones"), ("Perfect Chaos Orb", 4, "Lowest line out")];

    static string Rare(string kind, string name, string @base, int level, params string[] lines) =>
        $"Item Class: {kind}\nRarity: Rare\n{name}\n{@base}\n--------\nItem Level: {level}\n--------\n{string.Join('\n', lines)}";

    internal static string Stack(string name, int count) => $"Item Class: Stackable Currency\nRarity: Currency\n{name}\n--------\nStack Size: {count}/20";
}
