namespace ExileAlmanac.Market.Guessing;

/// <summary>Identifies one round of guessing prices.</summary>
/// <param name="Value">The underlying identifier.</param>
public record PriceRoundId(Guid Value) : EventSourceId<Guid>(Value)
{
    /// <summary>Represents an unset identity.</summary>
    public static readonly PriceRoundId NotSet = new(Guid.Empty);

    /// <summary>Converts a <see cref="Guid"/> to an identity.</summary>
    /// <param name="value">The identifier to convert.</param>
    public static implicit operator PriceRoundId(Guid value) => new(value);
}
