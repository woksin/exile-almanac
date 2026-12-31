using ExileAlmanac.Vault.Sales.Listing;

namespace ExileAlmanac.Vault.Sales.Repricing;

/// <summary>Changes what an unsold item is offered for.</summary>
/// <param name="SaleId">The sale.</param>
/// <param name="AskingDivine">The new asking price in Divine Orbs.</param>
[Command]
public record RepriceItem(SaleId SaleId, double AskingDivine)
{
    public Result<ItemRepriced, ValidationResult> Handle(Sale? sale, TimeProvider clock) => sale is { State: SaleState.Offered }
        ? new ItemRepriced(AskingDivine, clock.GetUtcNow())
        : ValidationResult.Error("This item is no longer for sale.", [nameof(SaleId)]);
}

public class RepriceItemValidator : CommandValidator<RepriceItem>
{
    public RepriceItemValidator() => RuleFor(command => command.AskingDivine).GreaterThan(0).WithMessage("Enter a price above zero.");
}

[EventType("item-repriced")]
public record ItemRepriced(double AskingDivine, DateTimeOffset RepricedAt);
