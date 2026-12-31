namespace ExileAlmanac.Atlas.Bests;

/// <summary>Identifies one timed run: a map run, or one character's time in one campaign area.</summary>
/// <param name="Value">The map run's identity, or the character and the area code.</param>
public record TimedRunId(string Value) : EventSourceId<string>(Value)
{
    /// <summary>Converts text to an identity.</summary>
    /// <param name="value">The run.</param>
    public static implicit operator TimedRunId(string value) => new(value);
}
