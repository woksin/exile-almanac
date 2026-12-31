namespace ExileAlmanac.Journal.Characters;

/// <summary>A character's name, which the game keeps unique within a league.</summary>
/// <param name="Value">The name as the log writes it.</param>
public record CharacterName(string Value) : EventSourceId<string>(Value)
{
    /// <summary>The longest name the almanac accepts.</summary>
    public const int MaximumLength = 64;

    /// <summary>Converts a name read from the log.</summary>
    /// <param name="value">The name.</param>
    public static implicit operator CharacterName(string value) => new(value);
}
