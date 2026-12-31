namespace ExileAlmanac.Workbench.Searches;

/// <summary>Identifies one saved search text.</summary>
/// <param name="Value">The underlying identifier.</param>
public record SearchId(Guid Value) : EventSourceId<Guid>(Value)
{
    /// <summary>Represents an unset identity.</summary>
    public static readonly SearchId NotSet = new(Guid.Empty);

    /// <summary>Converts a <see cref="Guid"/> to an identity.</summary>
    /// <param name="value">The identifier to convert.</param>
    public static implicit operator SearchId(Guid value) => new(value);
}
