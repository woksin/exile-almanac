using ExileAlmanac.Builds.Follow.Listing;
using ExileAlmanac.Journal.Characters;

namespace ExileAlmanac.Builds.Follow.Leaving;

/// <summary>Stops following the guide the player saw.</summary>
[Command]
public record LeaveBuild(CharacterName Character, Guid Revision)
{
    public Result<BuildLeft, ValidationResult> Handle(FollowedBuild? current) => current?.Revision == Revision
        ? new BuildLeft()
        : ValidationResult.Error("This is no longer the guide being followed.", [nameof(Revision)]);
}

public class LeaveBuildValidator : CommandValidator<LeaveBuild>
{
    public LeaveBuildValidator()
    {
        RuleFor(command => command.Character).Must(name => name is { Length: > 0 and <= CharacterName.MaximumLength } &&
            !string.IsNullOrWhiteSpace(name) && !name.Any(char.IsControl)).WithMessage("Choose one of your characters.");
        RuleFor(command => command.Revision).NotEmpty();
    }
}

[EventType("build-left")]
public record BuildLeft;
