namespace ExileAlmanac.Gear.Notebook;

/// <summary>One slot changing at one time.</summary>
/// <param name="At">When.</param>
/// <param name="Character">Whose slot.</param>
/// <param name="Slot">Which slot.</param>
/// <param name="Item">What is in it from then on, or null when it was left empty.</param>
/// <param name="Before">What was in it, or null.</param>
public record GearChange(DateTimeOffset At, string Character, GearSlot Slot, NotebookItem? Item, NotebookItem? Before);

/// <summary>
/// Works out who wore what from the times items were put on. An item is in one place at a time, so putting it on somewhere
/// takes it from where it was, and what it takes the place of is replaced.
/// </summary>
public static class Wardrobe
{
    /// <summary>Builds every change, oldest first.</summary>
    /// <param name="items">The items in the notebook.</param>
    /// <returns>The changes of every character.</returns>
    public static GearChange[] Changes(IEnumerable<NotebookItem> items)
    {
        var worn = new Dictionary<(string Character, GearSlot Slot), NotebookItem>();
        var changes = new List<GearChange>();
        var moves = items.SelectMany(item => item.Worn.SelectMany(wearing => Moves(item, wearing)))
            .OrderBy(move => move.At).ThenBy(move => move.On);
        foreach (var (at, on, item, wearing) in moves)
        {
            var place = (wearing.Character, wearing.Slot);
            var before = worn.GetValueOrDefault(place);
            if (on == (before?.Id == item.Id))
                continue;

            if (on)
            {
                foreach (var left in worn.Where(entry => entry.Value.Id == item.Id).Select(entry => entry.Key).ToArray())
                {
                    worn.Remove(left);
                    changes.Add(new(at, left.Character, left.Slot, null, item));
                }
                worn[place] = item;
            }
            else
            {
                worn.Remove(place);
            }
            changes.Add(new(at, wearing.Character, wearing.Slot, on ? item : null, before));
        }
        return [.. changes];
    }

    /// <summary>Gets what a character wore at some time.</summary>
    /// <param name="changes">The changes, oldest first.</param>
    /// <param name="character">The character.</param>
    /// <param name="at">The time.</param>
    /// <returns>The last change of each slot that had something in it, by slot.</returns>
    public static GearChange[] WornAt(IEnumerable<GearChange> changes, string character, DateTimeOffset at) =>
        [.. changes.Where(change => change.Character == character && change.At <= at)
            .GroupBy(change => change.Slot).Select(slot => slot.Last()).Where(change => change.Item is not null).OrderBy(change => change.Slot)];

    static IEnumerable<(DateTimeOffset At, bool On, NotebookItem Item, Wearing Wearing)> Moves(NotebookItem item, Wearing wearing)
    {
        yield return (wearing.At, true, item, wearing);
        if (wearing.TakenOffAt is { } takenOff)
            yield return (takenOff, false, item, wearing);
    }
}
