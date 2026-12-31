using Cratis.Arc.Chronicle.ReadModels;
using ExileAlmanac.Atlas.Drops.Listing;
using ExileAlmanac.Atlas.Waystones;
using ExileAlmanac.Gear.Notebook;
using ExileAlmanac.Gear.Reading;
using ExileAlmanac.Journal.Characters.Listing;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Keeping.Unread;

/// <summary>A line on an item that the almanac keeps but cannot make anything of.</summary>
/// <param name="Text">The line.</param>
/// <param name="Count">On how many kept items and found waystones it is.</param>
[ReadModel]
public record UnreadLine(string Text, int Count)
{
    // Lines the almanac knows the meaning of, although they read as plain text.
    static readonly HashSet<string> _known = new(StringComparer.Ordinal) { "Corrupted", "Unidentified", "Mirrored" };

    /// <summary>The unread lines of the notebook (which holds all gear) and of the waystones found, the most frequent first.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>The lines, again after every change.</returns>
    public static ISubject<IEnumerable<UnreadLine>> AllUnreadLines(IReadModels models) =>
        models.Observe<NotebookItem>().CombineLatest(
            models.Observe<Drop>(), models.Observe<ClaimedCharacter>(),
            (kept, drops, characters) => Build(
                [.. kept.Select(item => item.Item), .. drops.Select(drop => drop.Item).Where(item => Waystone.From(item) is not null)],
                characters.Select(character => character.Id.Value))).AsLiveQuery();

    /// <summary>Gathers the unread lines. A line with the name of a character or an item in it is left out whole.</summary>
    /// <param name="items">The items.</param>
    /// <param name="characters">The player's characters.</param>
    /// <returns>The lines.</returns>
    internal static IEnumerable<UnreadLine> Build(ItemText[] items, IEnumerable<string> characters)
    {
        // The name of a normal item is its base type, which is a word of the game and not a name.
        string[] names = [.. characters.Concat(items.Where(item => item.Rarity is "Rare" or "Unique" or "Magic").Select(item => item.Name))
            .Where(name => !string.IsNullOrWhiteSpace(name))];
        return [.. items
            .SelectMany(item => ItemReading.ReadSection(item.Lines).Where(line => line.Kind is ItemLineKind.Text or ItemLineKind.Unknown)
                .Select(line => line.Text).Distinct(StringComparer.Ordinal))
            .Where(line => !_known.Contains(line) && !names.Any(name => line.Contains(name, StringComparison.OrdinalIgnoreCase)))
            .GroupBy(line => line, StringComparer.Ordinal)
            .Select(lines => new UnreadLine(lines.Key, lines.Count()))
            .OrderByDescending(line => line.Count).ThenBy(line => line.Text, StringComparer.Ordinal)];
    }
}
