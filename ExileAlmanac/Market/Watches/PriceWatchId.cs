namespace ExileAlmanac.Market.Watches;

/// <summary>Identifies a price the player waits for.</summary>
/// <param name="Value">The underlying identifier.</param>
public record PriceWatchId(Guid Value) : EventSourceId<Guid>(Value)
{
    /// <summary>Represents an unset identity.</summary>
    public static readonly PriceWatchId NotSet = new(Guid.Empty);

    /// <summary>Converts a <see cref="Guid"/> to an identity.</summary>
    /// <param name="value">The identifier to convert.</param>
    public static implicit operator PriceWatchId(Guid value) => new(value);
}

/// <summary>Which way the price has to go.</summary>
public enum PriceDirection
{
    Unknown = 0,
    AtMost = 1,
    AtLeast = 2
}
