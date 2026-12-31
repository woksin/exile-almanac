using ExileAlmanac.Market.Watches.Listing;

namespace ExileAlmanac.Market.Watches.Setting;

/// <summary>Waits for an item to reach a price.</summary>
/// <param name="WatchId">The new watch.</param>
/// <param name="League">The league.</param>
/// <param name="ItemId">The item.</param>
/// <param name="ItemName">Its name.</param>
/// <param name="Direction">Whether to wait for the price to fall or to rise.</param>
/// <param name="Divine">The price to wait for, in Divine Orbs.</param>
[Command]
public record SetPriceWatch(PriceWatchId WatchId, string League, string ItemId, string ItemName, PriceDirection Direction, double Divine)
{
    public Result<PriceWatchSet, ValidationResult> Handle(PriceWatch? watch) =>
        watch is null
            ? new PriceWatchSet(League, ItemId, ItemName, Direction, Divine)
            : ValidationResult.Error("This price watch already exists.", [nameof(WatchId)]);
}

public class SetPriceWatchValidator : CommandValidator<SetPriceWatch>
{
    public SetPriceWatchValidator()
    {
        RuleFor(command => command.WatchId).NotNull().NotEqual(PriceWatchId.NotSet);
        RuleFor(command => command.League).NotEmpty();
        RuleFor(command => command.ItemId).NotEmpty();
        RuleFor(command => command.ItemName).NotEmpty();
        RuleFor(command => command.Direction).IsInEnum().NotEqual(PriceDirection.Unknown).WithMessage("Choose whether the price should fall or rise.");
        RuleFor(command => command.Divine).GreaterThan(0).WithMessage("Enter a price above zero.");
    }
}

[EventType("price-watch-set")]
public record PriceWatchSet(string League, string ItemId, string ItemName, PriceDirection Direction, double Divine);
