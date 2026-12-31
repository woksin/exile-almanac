using ExileAlmanac.Gear.Wanted.Listing;

namespace ExileAlmanac.Gear.Wanted.Wanting;

/// <summary>Starts looking for an item.</summary>
[Command]
public record WantItem(WishId WishId, WishDetails Details)
{
    public Result<ItemWanted, ValidationResult> Handle(WantedItem? wish, TimeProvider clock) => wish is null
        ? new ItemWanted(Details.Clean(), clock.GetUtcNow())
        : ValidationResult.Error("This wish already exists.", [nameof(WishId)]);
}

public class WantItemValidator : CommandValidator<WantItem>
{
    public WantItemValidator()
    {
        RuleFor(command => command.WishId).NotNull().NotEqual(WishId.NotSet);
        RuleFor(command => command.Details).NotNull().SetValidator(new WishDetailsValidator());
    }
}

[EventType("item-wanted")]
public record ItemWanted(WishDetails Details, DateTimeOffset WantedAt);
