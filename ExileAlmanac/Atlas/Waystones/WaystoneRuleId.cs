namespace ExileAlmanac.Atlas.Waystones;

/// <summary>Identifies one of the player's rules for waystones.</summary>
/// <param name="Value">The underlying identifier.</param>
public record WaystoneRuleId(Guid Value) : EventSourceId<Guid>(Value)
{
    /// <summary>Represents an unset identity.</summary>
    public static readonly WaystoneRuleId NotSet = new(Guid.Empty);

    /// <summary>Converts a <see cref="Guid"/> to an identity.</summary>
    /// <param name="value">The identifier to convert.</param>
    public static implicit operator WaystoneRuleId(Guid value) => new(value);
}
