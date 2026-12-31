namespace ExileAlmanac.Gear;

/// <summary>Identifies one item in the notebook.</summary>
/// <param name="Value">The underlying identifier.</param>
public record NotebookItemId(Guid Value) : EventSourceId<Guid>(Value)
{
    /// <summary>Represents an unset identity.</summary>
    public static readonly NotebookItemId NotSet = new(Guid.Empty);

    /// <summary>Converts a <see cref="Guid"/> to an identity.</summary>
    /// <param name="value">The identifier to convert.</param>
    public static implicit operator NotebookItemId(Guid value) => new(value);
}
