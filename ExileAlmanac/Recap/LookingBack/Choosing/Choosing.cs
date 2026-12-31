using ExileAlmanac.Recap.LookingBack.Listing;

namespace ExileAlmanac.Recap.LookingBack.Choosing;

/// <summary>Chooses something to try, to see how one number goes from now on.</summary>
/// <param name="TryId">The new try.</param>
/// <param name="About">The number to follow.</param>
/// <param name="Text">What to try, in the player's words.</param>
[Command]
public record ChooseSomethingToTry(TryId TryId, PlayMeasure About, string Text)
{
    public Result<SomethingToTryChosen, ValidationResult> Handle(ChosenTry? chosen, TimeProvider clock) => chosen is null
        ? new SomethingToTryChosen(About, Text.Trim(), clock.GetUtcNow())
        : ValidationResult.Error("You already chose to try this.", [nameof(TryId)]);
}

public class ChooseSomethingToTryValidator : CommandValidator<ChooseSomethingToTry>
{
    public ChooseSomethingToTryValidator()
    {
        RuleFor(command => command.TryId).NotNull().NotEqual(TryId.NotSet);
        RuleFor(command => command.About).IsInEnum().NotEqual(PlayMeasure.Unknown).WithMessage("Choose the number to follow.");
        RuleFor(command => command.Text).NotEmpty().WithMessage("Write what you want to try.").MaximumLength(300).WithMessage("Use at most 300 characters.");
    }
}

[EventType("something-to-try-chosen")]
public record SomethingToTryChosen(PlayMeasure About, string Text, DateTimeOffset ChosenAt);
