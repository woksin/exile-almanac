namespace ExileAlmanac.Atlas.Bosses;

/// <summary>Identifies one try at a boss: one instance of its arena, however many times it was entered.</summary>
/// <param name="Value">The area code and the instance's seed, as for a map run.</param>
public record BossTryId(string Value) : EventSourceId<string>(Value)
{
    /// <summary>Converts text to an identity.</summary>
    /// <param name="value">The area code and seed.</param>
    public static implicit operator BossTryId(string value) => new(value);
}
