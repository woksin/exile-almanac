using ExileAlmanac.Gear.Notebook;
using ExileAlmanac.Gear.Reading;
using ExileAlmanac.Gear.Resistances;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Characters.Listing;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Gear.Worn;

/// <summary>An item in a slot.</summary>
/// <param name="Slot">The slot.</param>
/// <param name="ItemId">The item in the notebook.</param>
/// <param name="Item">The item.</param>
/// <param name="Since">Since when.</param>
/// <param name="Level">The character's level then, or 0 when not known.</param>
/// <param name="Gives">What it adds to the totals.</param>
/// <param name="Lines">Its lines.</param>
public record WornItem(GearSlot Slot, NotebookItemId ItemId, ItemText Item, DateTimeOffset Since, int Level, StatTotal[] Gives, ItemLine[] Lines)
{
    /// <summary>Weapon damage and defences from the copied properties.</summary>
    public ItemNumbers? Numbers => ItemNumbers.Of(Item);
}

/// <summary>One slot that changed.</summary>
/// <param name="Slot">The slot.</param>
/// <param name="Item">What went in, or empty.</param>
/// <param name="Before">What came out, or empty.</param>
public record SlotChange(GearSlot Slot, string Item, string Before);

/// <summary>Deaths in one area while the same gear was worn.</summary>
/// <param name="AreaName">The area.</param>
/// <param name="Act">The campaign act, or 0.</param>
/// <param name="Kind">The kind of place.</param>
/// <param name="Count">How many.</param>
public record DeathsInArea(string AreaName, int Act, AreaKind Kind, int Count);

/// <summary>A stretch of time in which a character's gear stayed the same.</summary>
/// <param name="From">When it began.</param>
/// <param name="To">When the next change came, or null when it still lasts.</param>
/// <param name="Level">The character's level when it began, or 0 when not known.</param>
/// <param name="LevelAfter">The level when it ended, or 0 when not known.</param>
/// <param name="PlayedSeconds">How long the character was played meanwhile.</param>
/// <param name="Changes">What changed at the start; empty for the time before any gear was noted.</param>
/// <param name="Worn">What was worn.</param>
/// <param name="Totals">What it added up to.</param>
/// <param name="Resistances">The resistances, with what the player had last typed by the end of it.</param>
/// <param name="Deaths">The deaths meanwhile, the area with the most first.</param>
public record GearPeriod(
    DateTimeOffset From, DateTimeOffset? To, int Level, int LevelAfter, int PlayedSeconds, SlotChange[] Changes, WornItem[] Worn, StatTotal[] Totals,
    ResistanceTotal[] Resistances, DeathsInArea[] Deaths);

/// <summary>What one of the player's characters wears and wore.</summary>
/// <param name="Id">The character.</param>
/// <param name="Class">Its class, or empty.</param>
/// <param name="Level">Its level, or 0 when not known.</param>
/// <param name="Worn">What it wears, by slot.</param>
/// <param name="Totals">What that adds up to.</param>
/// <param name="Resistances">The resistances against their maximum.</param>
/// <param name="Note">What the player last typed about resistances.</param>
/// <param name="NoteLevel">The character's level at that time, or 0 when not known.</param>
/// <param name="History">Every period with the same gear, the latest first.</param>
[ReadModel]
public record CharacterGear(
    string Id, string Class, int Level, WornItem[] Worn, StatTotal[] Totals, ResistanceTotal[] Resistances, ResistanceNote? Note, int NoteLevel, GearPeriod[] History)
{
    // Filling several slots, or changing them one after the other, is one change of gear.
    static readonly TimeSpan _together = TimeSpan.FromMinutes(10);

    /// <summary>The gear of every claimed character, most recently played first.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>The gear, again after every change.</returns>
    public static ISubject<IEnumerable<CharacterGear>> GearOfMyCharacters(IReadModels models) => Observe(models).AsLiveQuery();

    internal static IObservable<IEnumerable<CharacterGear>> Observe(IReadModels models) =>
        models.Observe<NotebookItem>().CombineLatest(models.Observe<CharacterResistances>(), Timeline.Observe(models), models.Observe<ClaimedCharacter>(), Build);

    internal static IEnumerable<CharacterGear> Build(
        IEnumerable<NotebookItem> items, IEnumerable<CharacterResistances> resistances, Visit[] visits, IEnumerable<ClaimedCharacter> claims)
    {
        var changes = Wardrobe.Changes(items.Where(item => !item.Discarded));
        var notes = resistances.ToDictionary(character => character.Id.Value, character => character.Notes);
        var played = visits.ToLookup(visit => visit.Character);
        return [.. claims.Where(claim => !claim.Released).Select(claim => claim.Id.Value)
            .OrderByDescending(name => played[name].LastOrDefault()?.LeftAt).ThenBy(name => name, StringComparer.Ordinal)
            .Select(name => new Character(name, [.. changes.Where(change => change.Character == name)], notes.GetValueOrDefault(name) ?? [], [.. played[name]]).Gear())];
    }

    sealed record Character(string Name, GearChange[] Changes, ResistanceNote[] Notes, Visit[] Visits)
    {
        public CharacterGear Gear()
        {
            var worn = WornAt(DateTimeOffset.MaxValue);
            var totals = Totals(worn);
            var note = Notes.LastOrDefault();
            return new(
                Name, Visits.SelectMany(visit => visit.Levels).LastOrDefault()?.Class ?? string.Empty, LevelAt(DateTimeOffset.MaxValue), worn, totals,
                Resistances(totals, note), note, note is null ? 0 : LevelAt(note.At), [.. Periods().Reverse()]);
        }

        IEnumerable<GearPeriod> Periods()
        {
            var starts = new List<List<GearChange>>();
            foreach (var change in Changes)
            {
                if (starts.Count > 0 && change.At - starts[^1][^1].At <= _together)
                    starts[^1].Add(change);
                else
                    starts.Add([change]);
            }

            if (starts.Count == 0)
                yield break;

            // Deaths before the first gear was noted are shown as such, not left out.
            if (Visits.Any(visit => visit.Deaths.Any(at => at < starts[0][0].At)))
                yield return Period(Visits[0].EnteredAt, starts[0][0].At, []);

            for (var index = 0; index < starts.Count; index++)
                yield return Period(starts[index][0].At, index + 1 < starts.Count ? starts[index + 1][0].At : null, starts[index]);
        }

        GearPeriod Period(DateTimeOffset from, DateTimeOffset? to, List<GearChange> changed)
        {
            // The next change is already in effect at the moment this period ends.
            var end = to?.AddTicks(-1) ?? DateTimeOffset.MaxValue;
            var worn = WornAt(end);
            var totals = Totals(worn);
            return new(
                from, to, LevelAt(from), LevelAt(end), (int)Visits.Sum(visit => Overlap(visit, from, end).TotalSeconds),
                [.. changed.GroupBy(change => change.Slot).Select(slot => new SlotChange(slot.Key, slot.Last().Item?.Item.Name ?? string.Empty, slot.First().Before?.Item.Name ?? string.Empty))
                    .OrderBy(change => change.Slot)],
                worn, totals, Resistances(totals, Notes.LastOrDefault(note => note.At <= end)),
                [.. Visits.Select(visit => (visit.Area, Count: visit.Deaths.Count(at => at >= from && at <= end))).Where(entry => entry.Count > 0)
                    .GroupBy(entry => entry.Area).Select(area => new DeathsInArea(area.Key.Name, area.Key.Act, area.Key.Kind, area.Sum(entry => entry.Count)))
                    .OrderByDescending(area => area.Count)]);
        }

        WornItem[] WornAt(DateTimeOffset at) =>
            [.. Wardrobe.WornAt(Changes, Name, at).Select(change =>
            {
                var lines = ItemReading.Read(change.Item!.Text);
                return new WornItem(change.Slot, change.Item.Id, change.Item.Item, change.At, LevelAt(change.At), [.. ItemStats.Of([lines]).Where(total => total.Value != 0)], lines);
            })];

        ResistanceTotal[] Resistances(StatTotal[] totals, ResistanceNote? note) =>
            ResistanceTotals.Build(totals, note, note is { FromPanel: true } ? Totals(WornAt(note.At)) : []);

        int LevelAt(DateTimeOffset at) => Visits.SelectMany(visit => visit.Levels).LastOrDefault(gained => gained.At <= at)?.Level ?? 0;

        static StatTotal[] Totals(WornItem[] worn) =>
            [.. Enum.GetValues<GearStat>().Where(stat => stat != GearStat.Unknown).Select(stat => new StatTotal(stat, worn.Sum(item => item.Gives.Get(stat))))];

        static TimeSpan Overlap(Visit visit, DateTimeOffset from, DateTimeOffset to)
        {
            var start = visit.EnteredAt > from ? visit.EnteredAt : from;
            var end = visit.LeftAt < to ? visit.LeftAt : to;
            return end > start ? end - start : TimeSpan.Zero;
        }
    }
}
