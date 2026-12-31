using ExileAlmanac.Gear.Wanted.Listing;

namespace ExileAlmanac.Gear.Wanted.Finding;

/// <summary>Ends a search with the copied item and, if known, what it cost in Divine Orbs.</summary>
[Command]
public record FindWantedItem(WishId WishId, string Text, double? PaidDivine)
{
    public Result<WantedItemFound, ValidationResult> Handle(WantedItem? wish, TimeProvider clock) => wish is { IsOpen: true }
        ? new WantedItemFound(Text, PaidDivine, clock.GetUtcNow())
        : ValidationResult.Error("This wish is not open.", [nameof(WishId)]);
}

public class FindWantedItemValidator : CommandValidator<FindWantedItem>
{
    public FindWantedItemValidator()
    {
        RuleFor(command => command.WishId).NotNull().NotEqual(WishId.NotSet);
        RuleFor(command => command.Text).Must(text => WantedCopy.Parse(text) is not null).WithMessage("Paste the item you found first.");
        RuleFor(command => command.PaidDivine).Must(WishPrice.IsOptionalPrice).WithMessage("Enter a price of zero or more.");
    }
}

[EventType("wanted-item-found")]
public record WantedItemFound(string Text, double? PaidDivine, DateTimeOffset FoundAt);
