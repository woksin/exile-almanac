using ExileAlmanac.Vault.Savings.Listing;

namespace ExileAlmanac.Vault.Savings.GivingUp;

/// <summary>Stops saving for something without buying it.</summary>
/// <param name="SavingId">The goal.</param>
[Command]
public record GiveUpSaving(SavingId SavingId)
{
    public Result<SavingGivenUp, ValidationResult> Handle(Saving? saving, TimeProvider clock) => saving is { State: SavingState.Underway }
        ? new SavingGivenUp(clock.GetUtcNow())
        : ValidationResult.Error("You are no longer saving for this.", [nameof(SavingId)]);
}

[EventType("saving-given-up")]
public record SavingGivenUp(DateTimeOffset GivenUpAt);
