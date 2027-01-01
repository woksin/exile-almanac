using Cratis.Arc.Chronicle.ReadModels;
using ExileAlmanac.Gear.Comparing;
using ExileAlmanac.Gear.Notebook;
using ExileAlmanac.Gear.Reading;
using ExileAlmanac.Gear.Wanted.Listing;
using ExileAlmanac.Journal.Characters.Listing;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Gear.Wanted.Checking;

/// <summary>Checks one item without saving it. Copied text can be too long for a query address.</summary>
[Command]
public record CheckWantedItem(string Text)
{
    [Unprotected("Nothing is recorded. The screen checks again when the wishes change.")]
    public async Task<WantedItemCheck> Handle(IReadModels models)
    {
        var item = WantedCopy.Parse(Text)!;
        var wishes = await models.GetInstances<WantedItem>();
        var notebook = await models.GetInstances<NotebookItem>();
        var characters = await models.GetInstances<ClaimedCharacter>();
        var lines = WishMatch.LinesOf(item);
        var numbers = ItemNumbers.Of(item);
        return new(item.Name, item.Class, item.Lines.Any(ItemReading.IsUnidentified),
            [.. wishes.Where(wish => wish.IsOpen).Select(wish => WishMatch.Of(wish, item, lines, numbers?.Damage)).OrderByDescending(match => match.Meets)
                .ThenByDescending(match => match.RightClass).ThenBy(match => match.Name, StringComparer.OrdinalIgnoreCase)],
            CompareWorn(item, notebook, characters)) { Numbers = numbers };
    }

    WornComparison[] CompareWorn(ItemText item, IEnumerable<NotebookItem> notebook, IEnumerable<ClaimedCharacter> characters)
    {
        var slots = GearSlots.For(item);
        if (slots.Length == 0)
            return [];

        var changes = Wardrobe.Changes(notebook.Where(kept => !kept.Discarded));
        var lines = ItemReading.Read(Text);
        return [.. characters.Where(character => !character.Released).OrderBy(character => character.Id.Value, StringComparer.OrdinalIgnoreCase)
            .SelectMany(character => Wardrobe.WornAt(changes, character.Id.Value, DateTimeOffset.MaxValue))
            .Where(worn => slots.Contains(worn.Slot)).Select(worn => new WornComparison(
                worn.Character, worn.Slot, worn.Item!.Item.Name, ItemLines.Compare(ItemReading.Read(worn.Item.Text), lines))
            {
                Numbers = ItemNumbers.Of(worn.Item.Item)
            })];
    }
}

public class CheckWantedItemValidator : CommandValidator<CheckWantedItem>
{
    public CheckWantedItemValidator() => RuleFor(command => command.Text).Must(text => WantedCopy.Parse(text) is not null)
        .WithMessage("Copy an item with Ctrl+C and paste all of its text here.");
}

/// <summary>One worn item that could be replaced by the pasted one.</summary>
public record WornComparison(string Character, GearSlot Slot, string Item, ComparedLine[] Lines)
{
    public ItemNumbers? Numbers { get; init; }
}

/// <summary>What the copied item meets and how it compares to what is worn.</summary>
public record WantedItemCheck(string Name, string ItemClass, bool Unidentified, WishMatch[] Wishes, WornComparison[] Worn)
{
    public ItemNumbers? Numbers { get; init; }
}
