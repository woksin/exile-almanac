using ExileAlmanac.Gear.Wanted.Listing;

namespace ExileAlmanac.Gear.Wanted.Changing;

/// <summary>Changes what the player is looking for.</summary>
[Command]
public record ChangeWantedItem(WishId WishId, WishDetails Details)
{
    public Result<WantedItemChanged, ValidationResult> Handle(WantedItem? wish) => wish is { IsOpen: true }
        ? new WantedItemChanged(Details.Clean())
        : ValidationResult.Error("This wish is not open.", [nameof(WishId)]);
}

public class ChangeWantedItemValidator : CommandValidator<ChangeWantedItem>
{
    public ChangeWantedItemValidator()
    {
        RuleFor(command => command.WishId).NotNull().NotEqual(WishId.NotSet);
        RuleFor(command => command.Details).NotNull().SetValidator(new WishDetailsValidator());
    }
}

[EventType("wanted-item-changed")]
public record WantedItemChanged(WishDetails Details);
