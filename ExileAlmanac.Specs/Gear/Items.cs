using ExileAlmanac.Gear;
using ExileAlmanac.Gear.Keeping;
using ExileAlmanac.Gear.Notebook;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Specs.Gear;

/// <summary>Invented items, written the way the game copies them.</summary>
static class Items
{
    public static readonly DateTimeOffset Start = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

    public static string Text(string itemClass, string name, params string[] mods) =>
        $"Item Class: {itemClass}\nRarity: Rare\n{name}\nSome Base\n--------\nItem Level: 70\n--------\n{string.Join('\n', mods)}";

    public static NotebookItem Kept(string text, params Wearing[] worn) =>
        new(Guid.NewGuid(), text, ItemText.Parse(text)!, ItemOrigin.Dropped, 0, string.Empty, string.Empty, Start, worn, false);

    public static Wearing Worn(GearSlot slot, int day, int? takenOffDay = null, string character = "Mira") =>
        new(character, slot, Start.AddDays(day), takenOffDay is { } off ? Start.AddDays(off) : null);
}
