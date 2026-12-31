namespace ExileAlmanac.Recap.LookingBack;

/// <summary>Identifies an answer the player wrote down.</summary>
/// <param name="Value">The underlying identifier.</param>
public record ThoughtId(Guid Value) : EventSourceId<Guid>(Value)
{
    /// <summary>Represents an unset identity.</summary>
    public static readonly ThoughtId NotSet = new(Guid.Empty);

    /// <summary>Converts a <see cref="Guid"/> to an identity.</summary>
    /// <param name="value">The identifier to convert.</param>
    public static implicit operator ThoughtId(Guid value) => new(value);
}
