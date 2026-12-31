using ExileAlmanac.Vault.Savings.Listing;

namespace ExileAlmanac.Vault.Savings.Finishing;

/// <summary>Records that the player bought what they saved for.</summary>
/// <param name="SavingId">The goal.</param>
/// <param name="PaidDivine">What was paid in Divine Orbs, when the player says so.</param>
[Command]
public record FinishSaving(SavingId SavingId, double? PaidDivine)
{
    public Result<SavingFinished, ValidationResult> Handle(Saving? saving, TimeProvider clock) => saving is { State: SavingState.Underway }
        ? new SavingFinished(PaidDivine, clock.GetUtcNow())
        : ValidationResult.Error("You are no longer saving for this.", [nameof(SavingId)]);
}

public class FinishSavingValidator : CommandValidator<FinishSaving>
{
    public FinishSavingValidator() =>
        RuleFor(command => command.PaidDivine).GreaterThan(0).WithMessage("Enter a price above zero, or leave it empty.");
}

[EventType("saving-finished")]
public record SavingFinished(double? PaidDivine, DateTimeOffset FinishedAt);
