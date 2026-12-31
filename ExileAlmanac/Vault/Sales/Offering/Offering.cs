using ExileAlmanac.Vault.Items;
using ExileAlmanac.Vault.Sales.Listing;

namespace ExileAlmanac.Vault.Sales.Offering;

/// <summary>Notes that an item was put up for sale.</summary>
/// <param name="SaleId">The new sale.</param>
/// <param name="League">The league.</param>
/// <param name="ItemText">The item, copied from the game.</param>
/// <param name="AskingDivine">The asking price in Divine Orbs.</param>
[Command]
public record OfferItem(SaleId SaleId, string League, string ItemText, double AskingDivine)
{
    public Result<ItemOffered, ValidationResult> Handle(Sale? sale, TimeProvider clock) => sale is null
        ? new ItemOffered(League, Items.ItemText.Parse(ItemText)!, AskingDivine, clock.GetUtcNow())
        : ValidationResult.Error("This sale already exists.", [nameof(SaleId)]);
}

public class OfferItemValidator : CommandValidator<OfferItem>
{
    public OfferItemValidator()
    {
        RuleFor(command => command.SaleId).NotNull().NotEqual(SaleId.NotSet);
        RuleFor(command => command.League).NotEmpty().WithMessage("Choose a league on the Prices page first.");
        RuleFor(command => command.ItemText).Must(text => Items.ItemText.Parse(text) is not null)
            .WithMessage("This is not a copied item. In the game, point at the item, press Ctrl+C, and paste it here.");
        RuleFor(command => command.AskingDivine).GreaterThan(0).WithMessage("Enter a price above zero.");
    }
}

[EventType("item-offered")]
public record ItemOffered(string League, ItemText Item, double AskingDivine, DateTimeOffset OfferedAt);
