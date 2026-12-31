using ExileAlmanac.Journal.Characters.Listing;

namespace ExileAlmanac.Journal.Characters.Claiming;

/// <summary>
/// Says that a name in the log is one of the player's own characters. The log also names party members,
/// and nothing is recorded about a name until it is claimed.
/// </summary>
/// <param name="Name">The character.</param>
[Command]
public record ClaimCharacter(CharacterName Name)
{
    public IEnumerable<object> Handle(ClaimedCharacter? character) =>
        character is { Released: false } ? [] : [new CharacterClaimed()];
}

public class ClaimCharacterValidator : CommandValidator<ClaimCharacter>
{
    public ClaimCharacterValidator()
    {
        RuleFor(command => command.Name).NotNull().WithMessage("Choose a character name.");
        RuleFor(command => command.Name.Value)
            .NotEmpty().WithMessage("Choose a character name.")
            .MaximumLength(CharacterName.MaximumLength)
            .Must(name => !name.Any(char.IsControl)).WithMessage("A character name cannot contain control characters.")
            .OverridePropertyName(nameof(ClaimCharacter.Name))
            .When(command => command.Name is not null);
    }
}

[EventType("character-claimed")]
public record CharacterClaimed;
