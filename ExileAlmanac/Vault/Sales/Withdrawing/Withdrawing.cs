using ExileAlmanac.Vault.Sales.Listing;

namespace ExileAlmanac.Vault.Sales.Withdrawing;

/// <summary>Takes an unsold item off the market.</summary>
/// <param name="SaleId">The sale.</param>
[Command]
public record WithdrawItem(SaleId SaleId)
{
    public Result<ItemWithdrawn, ValidationResult> Handle(Sale? sale, TimeProvider clock) => sale is { State: SaleState.Offered }
        ? new ItemWithdrawn(clock.GetUtcNow())
        : ValidationResult.Error("This item is no longer for sale.", [nameof(SaleId)]);
}

[EventType("item-withdrawn")]
public record ItemWithdrawn(DateTimeOffset WithdrawnAt);
