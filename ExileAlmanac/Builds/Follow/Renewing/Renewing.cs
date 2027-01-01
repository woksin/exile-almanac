using ExileAlmanac.Builds.Follow.Listing;
using ExileAlmanac.Journal.Characters;

namespace ExileAlmanac.Builds.Follow.Renewing;

/// <summary>Replaces the code of the same guide without changing its name or source note.</summary>
[Command]
public record RenewFollowedBuild(CharacterName Character, Guid Revision, string Code)
{
    public Result<FollowedBuildRenewed, ValidationResult> Handle(FollowedBuild? current) => current?.Revision == Revision
        ? new FollowedBuildRenewed(Guid.NewGuid(), PobCode.ReadGuide(Code).Guide!)
        : ValidationResult.Error("This is no longer the guide being followed.", [nameof(Revision)]);
}

public class RenewFollowedBuildValidator : CommandValidator<RenewFollowedBuild>
{
    public RenewFollowedBuildValidator()
    {
        RuleFor(command => command.Character).Must(name => name is { Length: > 0 and <= CharacterName.MaximumLength } &&
            !string.IsNullOrWhiteSpace(name) && !name.Any(char.IsControl)).WithMessage("Choose one of your characters.");
        RuleFor(command => command.Revision).NotEmpty();
        RuleFor(command => command.Code).Custom((code, context) =>
        {
            if (PobCode.ReadGuide(code).Problem is { Length: > 0 } problem)
                context.AddFailure(problem);
        });
    }
}

[EventType("followed-build-renewed")]
public record FollowedBuildRenewed(Guid Revision, GuideSheet Guide);
