namespace ExileAlmanac.Atlas.Waystones;

/// <summary>Identifies a waystone the player said they were opening.</summary>
/// <param name="Value">The underlying identifier.</param>
public record OpenedWaystoneId(Guid Value) : EventSourceId<Guid>(Value)
{
    /// <summary>Represents an unset identity.</summary>
    public static readonly OpenedWaystoneId NotSet = new(Guid.Empty);

    /// <summary>Converts a <see cref="Guid"/> to an identity.</summary>
    /// <param name="value">The identifier to convert.</param>
    public static implicit operator OpenedWaystoneId(Guid value) => new(value);
}
