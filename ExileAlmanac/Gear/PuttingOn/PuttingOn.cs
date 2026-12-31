using Cratis.Arc.Chronicle.ReadModels;
using ExileAlmanac.Gear.Notebook;
using ExileAlmanac.Journal.Characters.Listing;

namespace ExileAlmanac.Gear.PuttingOn;

/// <summary>Notes that a character put an item on. What was in the slot before is replaced.</summary>
/// <param name="ItemId">The item.</param>
/// <param name="Character">Who wears it.</param>
/// <param name="Slot">Where.</param>
/// <param name="Since">Since when, or null for now.</param>
[Command]
public record PutOnItem(NotebookItemId ItemId, string Character, GearSlot Slot, DateTimeOffset? Since)
{
    [Unprotected("Only the item's own history decides this. A character released a moment later does not make it wrong.")]
    public async Task<Result<ItemPutOn, ValidationResult>> Handle(NotebookItem? item, IReadModels models, TimeProvider clock)
    {
        if (item is not { Discarded: false })
            return ValidationResult.Error("This item is not in the notebook.", [nameof(ItemId)]);

        if (!GearSlots.Fits(Slot, item.Item))
            return ValidationResult.Error($"{item.Item.Name} does not go in that slot.", [nameof(Slot)]);

        return (await models.GetInstances<ClaimedCharacter>()).Any(claim => claim.Id.Value == Character && !claim.Released)
            ? new ItemPutOn(Character, Slot, Since ?? clock.GetUtcNow())
            : ValidationResult.Error("This is not one of your characters. Add it on the Game log page first.", [nameof(Character)]);
    }
}

public class PutOnItemValidator : CommandValidator<PutOnItem>
{
    public PutOnItemValidator(TimeProvider clock)
    {
        RuleFor(command => command.Character).NotEmpty().WithMessage("Choose a character.");
        RuleFor(command => command.Slot).IsInEnum().NotEqual(GearSlot.Unknown).WithMessage("Choose a slot.");
        RuleFor(command => command.Since).Must(since => since is null || since <= clock.GetUtcNow().AddMinutes(5)).WithMessage("Choose a time that has passed.");
    }
}

[EventType("item-put-on")]
public record ItemPutOn(string Character, GearSlot Slot, DateTimeOffset PutOnAt);
