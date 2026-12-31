using ExileAlmanac.Recap.LookingBack.Listing;

namespace ExileAlmanac.Recap.LookingBack.WritingDown;

/// <summary>Writes down what the player thinks about a number that stood out.</summary>
/// <param name="ThoughtId">The new thought.</param>
/// <param name="About">The number it is about.</param>
/// <param name="Text">The player's words.</param>
[Command]
public record WriteThoughtDown(ThoughtId ThoughtId, PlayMeasure About, string Text)
{
    public Result<ThoughtWrittenDown, ValidationResult> Handle(Thought? thought, TimeProvider clock) => thought is null
        ? new ThoughtWrittenDown(About, Text.Trim(), clock.GetUtcNow())
        : ValidationResult.Error("This thought is already written down.", [nameof(ThoughtId)]);
}

public class WriteThoughtDownValidator : CommandValidator<WriteThoughtDown>
{
    public WriteThoughtDownValidator()
    {
        RuleFor(command => command.ThoughtId).NotNull().NotEqual(ThoughtId.NotSet);
        RuleFor(command => command.About).IsInEnum().NotEqual(PlayMeasure.Unknown).WithMessage("Choose the number this is about.");
        RuleFor(command => command.Text).NotEmpty().WithMessage("Write something first.").MaximumLength(1000).WithMessage("Use at most 1,000 characters.");
    }
}

[EventType("thought-written-down")]
public record ThoughtWrittenDown(PlayMeasure About, string Text, DateTimeOffset WrittenAt);
