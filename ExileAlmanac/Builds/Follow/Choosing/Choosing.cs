using ExileAlmanac.Builds.Follow.Listing;
using ExileAlmanac.Journal.Characters;

namespace ExileAlmanac.Builds.Follow.Choosing;

/// <summary>Chooses a stage by its position, or leaves the choice to the almanac when no stage is given.</summary>
[Command]
public record ChooseStage(CharacterName Character, Guid Revision, int? Stage)
{
    public Result<StageChosen, ValidationResult> Handle(FollowedBuild? current) => current?.Revision != Revision
        ? ValidationResult.Error("The guide changed. Look at the stages again before choosing one.", [nameof(Revision)])
        : Stage >= current.Guide.Stages.Length ? ValidationResult.Error("Choose a stage in this guide.", [nameof(Stage)]) : new StageChosen(Stage);
}

public class ChooseStageValidator : CommandValidator<ChooseStage>
{
    public ChooseStageValidator()
    {
        RuleFor(command => command.Character).Must(name => name is { Length: > 0 and <= CharacterName.MaximumLength } &&
            !string.IsNullOrWhiteSpace(name) && !name.Any(char.IsControl)).WithMessage("Choose one of your characters.");
        RuleFor(command => command.Revision).NotEmpty();
        RuleFor(command => command.Stage).GreaterThanOrEqualTo(0);
    }
}

[EventType("stage-chosen")]
public record StageChosen(int? Stage);
