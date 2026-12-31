namespace ExileAlmanac.Builds;

/// <summary>Identifies one saved version of a character's build.</summary>
/// <param name="Value">The underlying identifier.</param>
public record BuildVersionId(Guid Value) : EventSourceId<Guid>(Value)
{
    /// <summary>Represents an unset identity.</summary>
    public static readonly BuildVersionId NotSet = new(Guid.Empty);

    /// <summary>Converts a <see cref="Guid"/> to an identity.</summary>
    /// <param name="value">The identifier to convert.</param>
    public static implicit operator BuildVersionId(Guid value) => new(value);
}
