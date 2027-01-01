using ExileAlmanac.Gear.Comparing;
using ExileAlmanac.Gear.Reading;
using ExileAlmanac.Gear.Resistances;
using ExileAlmanac.Gear.Worn;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Gear.Trying;

/// <summary>A total that would change.</summary>
/// <param name="Stat">The stat.</param>
/// <param name="Before">What it is.</param>
/// <param name="After">What it would be.</param>
public record StatChange(GearStat Stat, double Before, double After);

/// <summary>A resistance before and after.</summary>
/// <param name="Before">What it is.</param>
/// <param name="After">What it would be.</param>
/// <param name="FallsBelowMaximum">Whether it is at its maximum now and would not be after.</param>
public record ResistanceChange(ResistanceTotal Before, ResistanceTotal After, bool FallsBelowMaximum);

/// <summary>Another worn item that gives more of a resistance than would be needed.</summary>
/// <param name="Slot">Where it is worn.</param>
/// <param name="Item">The item.</param>
/// <param name="Element">Which resistance.</param>
/// <param name="Gives">How much it gives.</param>
/// <param name="Spare">How much of that could go without falling below the maximum.</param>
public record SpareResistance(GearSlot Slot, string Item, GearStat Element, double Gives, double Spare);

/// <summary>What would change if a character wore another item.</summary>
/// <param name="Problem">Why it cannot be worked out, or empty.</param>
/// <param name="Item">The name of the item.</param>
/// <param name="Replaces">What is in the slot now, or empty.</param>
/// <param name="Stats">Every total that would change.</param>
/// <param name="Resistances">The four resistances before and after.</param>
/// <param name="Spare">Other worn items with resistance to spare after the change.</param>
/// <param name="Lines">The two items side by side.</param>
[ReadModel]
public record GearTrial(
    string Problem, string Item, string Replaces, StatChange[] Stats, ResistanceChange[] Resistances, SpareResistance[] Spare, ComparedLine[] Lines)
{
    public ItemNumbers? WornNumbers { get; init; }

    public ItemNumbers? PastedNumbers { get; init; }

    /// <summary>Tries an item in a slot without recording anything.</summary>
    /// <param name="character">The character.</param>
    /// <param name="slot">The slot.</param>
    /// <param name="text">The item, copied from the game.</param>
    /// <param name="models">The read models.</param>
    /// <returns>What would change, again whenever the gear does.</returns>
    public static ISubject<GearTrial> TryItem(string character, GearSlot slot, string text, IReadModels models) =>
        CharacterGear.Observe(models).Select(all => Try(all.FirstOrDefault(gear => gear.Id == character), slot, text)).AsLiveQuery();

    internal static GearTrial Try(CharacterGear? gear, GearSlot slot, string? text)
    {
        if (gear is null)
            return Failed("Choose one of your characters.");
        if (ItemText.Parse(text) is not { } item)
            return Failed("This is not a copied item. In the game, point at the item, press Ctrl+C, and paste it here.");
        if (GearSlots.WhyNot(slot, item) is { Length: > 0 } reason)
            return Failed(reason);

        var lines = ItemReading.Read(text!);
        var gives = ItemStats.Of([lines]);
        var current = gear.Worn.FirstOrDefault(worn => worn.Slot == slot);
        StatTotal[] after = [.. gear.Totals.Select(total => total with { Value = total.Value - (current?.Gives.Get(total.Stat) ?? 0) + gives.Get(total.Stat) })];
        ResistanceChange[] resistances = [.. gear.Resistances.Select(before => Change(before, after))];
        return new(
            string.Empty, item.Name, current?.Item.Name ?? string.Empty,
            [.. gear.Totals.Zip(after, (before, then) => new StatChange(before.Stat, before.Value, then.Value)).Where(change => change.Before != change.After)],
            resistances,
            [.. gear.Worn.Where(worn => worn.Slot != slot).SelectMany(worn => Spares(worn, resistances))],
            ItemLines.Compare(current?.Lines ?? [], lines))
        {
            WornNumbers = current?.Numbers,
            PastedNumbers = ItemNumbers.Of(item)
        };
    }

    static ResistanceChange Change(ResistanceTotal before, StatTotal[] gear)
    {
        // What comes from elsewhere is known by now, so it can be added as if it had been typed that way.
        var elsewhere = before.FromElsewhere ?? 0;
        var note = before.FromElsewhere is null ? null : new ResistanceNote(default, false, 0, elsewhere, elsewhere, elsewhere, elsewhere);
        var after = ResistanceTotals.Build(gear, note, []).First(total => total.Element == before.Element);
        return new(before, after, before.Missing <= 0 && after.Missing > 0);
    }

    static IEnumerable<SpareResistance> Spares(WornItem worn, ResistanceChange[] resistances) =>
        from change in resistances
        let gives = worn.Gives.Get(change.After.Element)
        where change.After.Missing < 0 && gives > 0
        select new SpareResistance(worn.Slot, worn.Item.Name, change.After.Element, gives, Math.Min(gives, -change.After.Missing!.Value));

    static GearTrial Failed(string problem) => new(problem, string.Empty, string.Empty, [], [], [], []);
}
