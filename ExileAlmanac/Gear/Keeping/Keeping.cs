using ExileAlmanac.Gear.Notebook;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Gear.Keeping;

/// <summary>How the player came by an item.</summary>
public enum ItemOrigin
{
    Unknown = 0,
    Dropped = 1,
    Crafted = 2,
    Bought = 3,
    Reward = 4
}

/// <summary>Keeps an item in the notebook.</summary>
/// <param name="ItemId">The new entry.</param>
/// <param name="Text">The item, copied from the game.</param>
/// <param name="Origin">How the player came by it.</param>
/// <param name="PaidDivine">What was paid, in Divine Orbs; 0 unless it was bought.</param>
/// <param name="League">The league, or empty.</param>
/// <param name="Craft">The crafting project it came out of, or empty.</param>
/// <param name="Note">What to remember about it.</param>
[Command]
public record KeepItem(NotebookItemId ItemId, string Text, ItemOrigin Origin, double PaidDivine, string League, string Craft, string Note)
{
    public Result<ItemKept, ValidationResult> Handle(NotebookItem? item, TimeProvider clock) => item is null
        ? new ItemKept(Text, Origin, Origin == ItemOrigin.Bought ? PaidDivine : 0, League, Origin == ItemOrigin.Crafted ? Craft : string.Empty, Note.Trim(), clock.GetUtcNow())
        : ValidationResult.Error("This item is already in the notebook.", [nameof(ItemId)]);
}

public class KeepItemValidator : CommandValidator<KeepItem>
{
    public KeepItemValidator()
    {
        RuleFor(command => command.ItemId).NotNull().NotEqual(NotebookItemId.NotSet);
        RuleFor(command => command.Text).Must(text => ItemText.Parse(text) is not null)
            .WithMessage("This is not a copied item. In the game, point at the item, press Ctrl+C, and paste it here.");
        RuleFor(command => command.Origin).IsInEnum();
        RuleFor(command => command.PaidDivine).GreaterThanOrEqualTo(0).WithMessage("A price cannot be below zero.");
        RuleFor(command => command.League).NotNull();
        RuleFor(command => command.Craft).NotNull();
        RuleFor(command => command.Note).NotNull().MaximumLength(500).WithMessage("Use at most 500 characters.");
    }
}

/// <summary>The player kept an item. The text is stored as it was copied, so a better reader can read it again later.</summary>
[EventType("item-kept")]
public record ItemKept(string Text, ItemOrigin Origin, double PaidDivine, string League, string Craft, string Note, DateTimeOffset KeptAt);
