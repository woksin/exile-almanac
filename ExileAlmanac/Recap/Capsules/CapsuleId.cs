namespace ExileAlmanac.Recap.Capsules;

/// <summary>Identifies one time capsule.</summary>
/// <param name="Value">The underlying identifier.</param>
public record CapsuleId(Guid Value) : EventSourceId<Guid>(Value)
{
    /// <summary>Represents an unset identity.</summary>
    public static readonly CapsuleId NotSet = new(Guid.Empty);

    /// <summary>Converts a <see cref="Guid"/> to an identity.</summary>
    /// <param name="value">The identifier to convert.</param>
    public static implicit operator CapsuleId(Guid value) => new(value);
}
