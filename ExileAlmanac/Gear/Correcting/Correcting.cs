using ExileAlmanac.Gear.Keeping;
using ExileAlmanac.Gear.Notebook;

namespace ExileAlmanac.Gear.Correcting;

/// <summary>Corrects how the player came by an item, or what was paid for it.</summary>
/// <param name="ItemId">The item.</param>
/// <param name="Origin">How the player came by it.</param>
/// <param name="PaidDivine">What was paid, in Divine Orbs; 0 unless it was bought.</param>
/// <param name="Craft">The crafting project it came out of, or empty.</param>
[Command]
public record CorrectItemOrigin(NotebookItemId ItemId, ItemOrigin Origin, double PaidDivine, string Craft)
{
    public Result<ItemOriginCorrected, ValidationResult> Handle(NotebookItem? item, TimeProvider clock) => item is { Discarded: false }
        ? new ItemOriginCorrected(Origin, Origin == ItemOrigin.Bought ? PaidDivine : 0, Origin == ItemOrigin.Crafted ? Craft : string.Empty, clock.GetUtcNow())
        : ValidationResult.Error("This item is not in the notebook.", [nameof(ItemId)]);
}

public class CorrectItemOriginValidator : CommandValidator<CorrectItemOrigin>
{
    public CorrectItemOriginValidator()
    {
        RuleFor(command => command.Origin).IsInEnum();
        RuleFor(command => command.PaidDivine).GreaterThanOrEqualTo(0).WithMessage("A price cannot be below zero.");
        RuleFor(command => command.Craft).NotNull();
    }
}

[EventType("item-origin-corrected")]
public record ItemOriginCorrected(ItemOrigin Origin, double PaidDivine, string Craft, DateTimeOffset CorrectedAt);
