using ExileAlmanac.Market.Watches.Listing;

namespace ExileAlmanac.Market.Watches.Dropping;

/// <summary>Stops waiting for a price.</summary>
/// <param name="WatchId">The watch.</param>
[Command]
public record DropPriceWatch(PriceWatchId WatchId)
{
    public Result<PriceWatchDropped, ValidationResult> Handle(PriceWatch? watch) =>
        watch is { Dropped: false }
            ? new PriceWatchDropped()
            : ValidationResult.Error("This price watch no longer exists.", [nameof(WatchId)]);
}

[EventType("price-watch-dropped")]
public record PriceWatchDropped;
