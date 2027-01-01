using Cratis.Chronicle.EventSequences;
using ExileAlmanac.Builds.Follow.Leaving;
using ExileAlmanac.Builds.Follow.Listing;
using ExileAlmanac.Journal.Characters;
using ExileAlmanac.Journal.Characters.Listing;

namespace ExileAlmanac.Builds.Follow.Following;

/// <summary>Begins following a guide, leaving the previous one only when the player confirmed which one to replace.</summary>
[Command]
public record FollowBuild(CharacterName Character, string Name, string Code, string Note, Guid? Replaces)
{
    public Result<IEnumerable<EventForEventSourceId>, ValidationResult> Handle(FollowedBuild? current, ClaimedCharacter? claim)
    {
        if (claim is not { Released: false })
            return ValidationResult.Error("Choose one of your characters.", [nameof(Character)]);
        if (current?.Revision != Replaces)
            return ValidationResult.Error("The guide being followed changed. Look at it again before replacing it.", [nameof(Replaces)]);

        var followed = new BuildFollowed(Guid.NewGuid(), Name.Trim(), PobCode.ReadGuide(Code).Guide!, Note.Trim());
        return current is null ? new EventForEventSourceId[] { new(Character, followed) }
            : new EventForEventSourceId[] { new(Character, new BuildLeft()), new(Character, followed) };
    }
}

public class FollowBuildValidator : CommandValidator<FollowBuild>
{
    public FollowBuildValidator()
    {
        RuleFor(command => command.Character).Must(name => name is { Length: > 0 and <= CharacterName.MaximumLength } &&
            !string.IsNullOrWhiteSpace(name) && !name.Any(char.IsControl)).WithMessage("Choose one of your characters.");
        RuleFor(command => command.Name).NotEmpty().MaximumLength(80).WithMessage("Enter a guide name of at most 80 characters.");
        RuleFor(command => command.Note).NotNull().MaximumLength(500).WithMessage("Use at most 500 characters.");
        RuleFor(command => command.Code).Custom((code, context) =>
        {
            if (PobCode.ReadGuide(code).Problem is { Length: > 0 } problem)
                context.AddFailure(problem);
        });
    }
}

[EventType("build-followed")]
public record BuildFollowed(Guid Revision, string Name, GuideSheet Guide, string Note);
