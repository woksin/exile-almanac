using ExileAlmanac.Journal.Characters.Listing;

namespace ExileAlmanac.Journal.Characters.Releasing;

/// <summary>Takes back a claim. What was already recorded stays, but it is no longer shown as the player's own.</summary>
/// <param name="Name">The character.</param>
[Command]
public record ReleaseCharacter(CharacterName Name)
{
    public Result<CharacterReleased, ValidationResult> Handle(ClaimedCharacter? character) =>
        character is { Released: false }
            ? new CharacterReleased()
            : ValidationResult.Error("This character is not one of yours.", [nameof(Name)]);
}

[EventType("character-released")]
public record CharacterReleased;
