namespace ExileAlmanac.Campaign.Levelling;

/// <summary>Identifies an area by the code the game's log uses, the same for every character.</summary>
/// <param name="Value">The code.</param>
public record AreaCode(string Value) : EventSourceId<string>(Value)
{
    /// <summary>Converts text to an identity.</summary>
    /// <param name="value">The code.</param>
    public static implicit operator AreaCode(string value) => new(value);
}
