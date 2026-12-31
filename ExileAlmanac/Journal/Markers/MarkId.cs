namespace ExileAlmanac.Journal.Markers;

/// <summary>Identifies one mark on a day.</summary>
/// <param name="Value">The underlying identifier.</param>
public record MarkId(Guid Value) : EventSourceId<Guid>(Value)
{
    /// <summary>Represents an unset identity.</summary>
    public static readonly MarkId NotSet = new(Guid.Empty);

    /// <summary>Converts a <see cref="Guid"/> to an identity.</summary>
    /// <param name="value">The identifier to convert.</param>
    public static implicit operator MarkId(Guid value) => new(value);
}
