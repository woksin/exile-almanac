using Cratis.Arc.Chronicle.ReadModels;
using ExileAlmanac.Atlas.Waystones;
using ExileAlmanac.Gear.Notebook;
using ExileAlmanac.Gear.Reading;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Gear.LookingAt;

/// <summary>Which answers a copied item can have.</summary>
public enum CopiedItemKind
{
    Nonsense = 0,
    Gear = 1,
    Waystone = 2,
    Stack = 3,
    Unknown = 4
}

/// <summary>The latest notebook entry with the same identifying copy.</summary>
public record NotebookCopy(NotebookItemId Id, DateTimeOffset KeptAt);

/// <summary>What the clipboard holds and whether the notebook already has a copy.</summary>
public record CopiedItemAnswer(CopiedItemKind Kind, ItemText? Item, GearSlot[] Slots, ItemNumbers? Numbers, NotebookCopy? Kept)
{
    internal static CopiedItemAnswer Read(string text)
    {
        if (text.Length > ItemText.MaximumLength || ItemText.ParseAll(text) is not [var item])
            return new(CopiedItemKind.Nonsense, null, [], null, null);

        var slots = GearSlots.For(item);
        var kind = slots.Length > 0 ? CopiedItemKind.Gear :
            Waystone.From(item) is not null ? CopiedItemKind.Waystone :
            IsStack(text, item) ? CopiedItemKind.Stack :
            CopiedItemKind.Unknown;
        return new(kind, item, slots, kind == CopiedItemKind.Gear ? ItemNumbers.Of(item) : null, null);
    }

    static bool IsStack(string text, ItemText item) => item.Stack > 1 || item.Rarity.Equals("Currency", StringComparison.OrdinalIgnoreCase)
        || ItemText.Sections(text).Skip(1).SelectMany(section => section).Any(line => line.StartsWith("Stack Size:", StringComparison.Ordinal));

    internal CopiedItemAnswer WithNotebook(IEnumerable<NotebookItem> items)
    {
        if (Item is null || ItemReading.Fingerprint(Item) is not { } fingerprint)
            return this;

        var match = items.Where(entry => !entry.Discarded && string.Equals(entry.Item.Class, Item.Class, StringComparison.OrdinalIgnoreCase)
            && ItemReading.Fingerprint(entry.Item) == fingerprint).MaxBy(entry => entry.KeptAt);
        return this with { Kept = match is null ? null : new(match.Id, match.KeptAt) };
    }
}

/// <summary>Reads a clipboard copy without saving it. The body can hold copies too long for a query address.</summary>
[Command]
public record LookAtCopiedItem(string Text, bool ReadNotebook)
{
    [Unprotected("The answer reads existing notebook entries. Nothing is recorded.")]
    public async Task<CopiedItemAnswer> Handle(IReadModels models)
    {
        var answer = CopiedItemAnswer.Read(Text);
        return ReadNotebook && answer.Kind == CopiedItemKind.Gear ? answer.WithNotebook(await models.GetInstances<NotebookItem>()) : answer;
    }
}

public class LookAtCopiedItemValidator : CommandValidator<LookAtCopiedItem>
{
    public LookAtCopiedItemValidator() => RuleFor(command => command.Text).NotEmpty().MaximumLength(ItemText.MaximumLength);
}
