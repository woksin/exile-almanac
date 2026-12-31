using ExileAlmanac.Journal.Characters.Claiming;
using ExileAlmanac.Journal.Characters.Releasing;

namespace ExileAlmanac.Journal.Characters.Listing;

/// <summary>A name the player has said is theirs.</summary>
/// <param name="Id">The character.</param>
/// <param name="Released">Whether the claim was taken back.</param>
[ReadModel]
public record ClaimedCharacter(CharacterName Id, bool Released)
{
    public static ClaimedCharacter Reduce(CharacterClaimed claimed, ClaimedCharacter? current, EventContext context) =>
        new(context.EventSourceId.Value, false);

    public static ClaimedCharacter? Reduce(CharacterReleased released, ClaimedCharacter? current) =>
        current is null ? null : current with { Released = true };
}
