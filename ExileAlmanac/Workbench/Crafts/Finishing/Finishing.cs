using ExileAlmanac.Workbench.Crafts.Listing;

namespace ExileAlmanac.Workbench.Crafts.Finishing;

/// <summary>Finishes a craft with what the item turned out to be worth.</summary>
/// <param name="CraftId">The project.</param>
/// <param name="ResultDivine">What it is worth, in Divine Orbs; 0 for a failed one.</param>
/// <param name="Lesson">What to remember next time.</param>
[Command]
public record FinishCraft(CraftId CraftId, double ResultDivine, string Lesson)
{
    public Result<CraftFinished, ValidationResult> Handle(Craft? craft, TimeProvider clock) => craft is { State: CraftState.Underway }
        ? new CraftFinished(ResultDivine, Lesson.Trim(), clock.GetUtcNow())
        : ValidationResult.Error("This craft is not underway.", [nameof(CraftId)]);
}

public class FinishCraftValidator : CommandValidator<FinishCraft>
{
    public FinishCraftValidator()
    {
        RuleFor(command => command.ResultDivine).GreaterThanOrEqualTo(0).WithMessage("A result cannot be worth less than zero.");
        RuleFor(command => command.Lesson).NotNull().MaximumLength(500).WithMessage("Use at most 500 characters.");
    }
}

[EventType("craft-finished")]
public record CraftFinished(double ResultDivine, string Lesson, DateTimeOffset FinishedAt);
