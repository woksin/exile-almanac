using ExileAlmanac.Gear.Notebook;
using ExileAlmanac.Gear.Reading;
using ExileAlmanac.Gear.Worn;

namespace ExileAlmanac.Gear.Mixing;

/// <summary>A piece with the numbers needed for the search; the empty slot has no piece.</summary>
internal sealed record MixCandidate(MixPiece? Piece, string ItemClass, GearSlot[] Fits, double[] Gives, string[] Requirements)
{
    internal const int Count = (int)GearStat.MovementSpeed + 1;

    internal static MixCandidate From(WornItem? worn) => worn is null ?
        new(null, string.Empty, [], new double[Count], []) :
        new(new(worn.ItemId.Value, worn.Item.Name, string.Empty), worn.Item.Class, [worn.Slot], Values(worn.Gives), MixRequirements.Read(worn.Item));

    internal static IEnumerable<MixCandidate> Spares(KeptItem[] items, CharacterGear gear, MixGoals goals, int level, GearSlot[] unlocked)
    {
        var worn = gear.Worn.Select(one => one.ItemId.Value).ToHashSet();
        var excluded = (goals.Excluded ?? []).ToHashSet();
        var characters = (goals.Characters ?? []).ToHashSet(StringComparer.Ordinal);
        foreach (var item in items.OrderBy(item => item.Id.Value))
        {
            if (worn.Contains(item.Id.Value) || excluded.Contains(item.Id.Value) || !item.Slots.Any(unlocked.Contains))
                continue;

            var owner = item.Place == ItemPlace.Worn ? item.Life.LastOrDefault(moment => moment.Kind == ItemMomentKind.PutOn)?.Character : null;
            var canBorrow = goals.IncludeOtherCharacters && owner is not null && owner != gear.Id && characters.Contains(owner);
            if (item.Place != ItemPlace.Kept && !canBorrow)
                continue;

            var requirements = MixRequirements.Read(item.Item);
            if (MixRequirements.Fits(requirements, level))
                yield return new(new(item.Id.Value, item.Item.Name, owner ?? string.Empty), item.Item.Class, item.Slots, Values(ItemStats.Of([item.Lines])), requirements);
        }
    }

    static double[] Values(StatTotal[] totals)
    {
        var values = new double[Count];
        foreach (var total in totals)
            values[(int)total.Stat] = double.IsFinite(total.Value) ? total.Value : 0;
        return values;
    }
}
