using ExileAlmanac.Gear.Wanted.Listing;

namespace ExileAlmanac.Gear.Wanted.GivingUp;

/// <summary>Records that the player stopped looking for an item.</summary>
[Command]
public record GiveUpSearch(WishId WishId)
{
    public Result<SearchGivenUp, ValidationResult> Handle(WantedItem? wish, TimeProvider clock) => wish is { IsOpen: true }
        ? new SearchGivenUp(clock.GetUtcNow())
        : ValidationResult.Error("This wish is not open.", [nameof(WishId)]);
}

public class GiveUpSearchValidator : CommandValidator<GiveUpSearch>
{
    public GiveUpSearchValidator() => RuleFor(command => command.WishId).NotNull().NotEqual(WishId.NotSet);
}

[EventType("search-given-up")]
public record SearchGivenUp(DateTimeOffset GaveUpAt);
