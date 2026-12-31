namespace ExileAlmanac.Atlas.Runs;

/// <summary>Identifies one map instance, however many portals were used to enter it.</summary>
/// <param name="Value">The area code and the instance's seed.</param>
public record MapRunId(string Value) : EventSourceId<string>(Value)
{
    /// <summary>Converts text to an identity.</summary>
    /// <param name="value">The area code and seed.</param>
    public static implicit operator MapRunId(string value) => new(value);
}
