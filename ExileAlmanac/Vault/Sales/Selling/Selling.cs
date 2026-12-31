using ExileAlmanac.Vault.Sales.Listing;

namespace ExileAlmanac.Vault.Sales.Selling;

/// <summary>Records that an offered item was sold.</summary>
/// <param name="SaleId">The sale.</param>
/// <param name="Divine">What it sold for, in Divine Orbs.</param>
[Command]
public record SellItem(SaleId SaleId, double Divine)
{
    public Result<ItemSold, ValidationResult> Handle(Sale? sale, TimeProvider clock) => sale is { State: SaleState.Offered }
        ? new ItemSold(Divine, clock.GetUtcNow())
        : ValidationResult.Error("This item is no longer for sale.", [nameof(SaleId)]);
}

public class SellItemValidator : CommandValidator<SellItem>
{
    public SellItemValidator() => RuleFor(command => command.Divine).GreaterThan(0).WithMessage("Enter a price above zero.");
}

[EventType("item-sold")]
public record ItemSold(double Divine, DateTimeOffset SoldAt);
