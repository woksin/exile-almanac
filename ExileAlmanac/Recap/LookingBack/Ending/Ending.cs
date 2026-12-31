using ExileAlmanac.Recap.LookingBack.Listing;

namespace ExileAlmanac.Recap.LookingBack.Ending;

/// <summary>Stops trying something. Play from now on no longer counts towards it.</summary>
/// <param name="TryId">The try.</param>
[Command]
public record EndTrying(TryId TryId)
{
    public Result<TryingEnded, ValidationResult> Handle(ChosenTry? chosen, TimeProvider clock) => chosen is { EndedAt: null }
        ? new TryingEnded(clock.GetUtcNow())
        : ValidationResult.Error("You are not trying this now.", [nameof(TryId)]);
}

[EventType("trying-ended")]
public record TryingEnded(DateTimeOffset EndedAt);
