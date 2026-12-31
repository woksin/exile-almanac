namespace ExileAlmanac.Recap.LookingBack;

/// <summary>Identifies something the player set out to try.</summary>
/// <param name="Value">The underlying identifier.</param>
public record TryId(Guid Value) : EventSourceId<Guid>(Value)
{
    /// <summary>Represents an unset identity.</summary>
    public static readonly TryId NotSet = new(Guid.Empty);

    /// <summary>Converts a <see cref="Guid"/> to an identity.</summary>
    /// <param name="value">The identifier to convert.</param>
    public static implicit operator TryId(Guid value) => new(value);
}
