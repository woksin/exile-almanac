using ExileAlmanac.Gear;
using ExileAlmanac.Gear.Mixing;
using ExileAlmanac.Gear.Notebook;
using ExileAlmanac.Gear.Resistances;
using ExileAlmanac.Gear.Worn;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Specs.Gear.Mixing.for_GearMix.given;

static class MixItems
{
    internal static GearMix Find(NotebookItem[] items, MixGoals goals, int workLimit = 300_000, CharacterResistances[]? resistances = null) =>
        GearMix.Make(CharacterGear.Build(items, resistances ?? [], [Played], [new("Mira", false)]).Single(),
            KeptItem.Build(items, [], []), goals, workLimit);

    static Visit Played => new(PlaySessionId.For(Items.Start), new("G3_1", "Jungle", 3, 33, AreaKind.Campaign), 33, 1, Items.Start,
        Items.Start.AddHours(1), "Mira", false, 50, [], [new(50, "Monk", Items.Start)], []);

    internal static NotebookItem Piece(string itemClass, string name, params string[] stats) => Items.Kept(Items.Text(itemClass, name, stats));

    internal static NotebookItem Worn(GearSlot slot, string itemClass, string name, params string[] stats) =>
        Piece(itemClass, name, stats) with { Worn = [Items.Worn(slot, 1)] };
}
