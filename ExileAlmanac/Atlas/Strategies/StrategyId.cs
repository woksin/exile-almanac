namespace ExileAlmanac.Atlas.Strategies;

/// <summary>Identifies one stretch of mapping with the same plan.</summary>
/// <param name="Value">The underlying identifier.</param>
public record StrategyId(Guid Value) : EventSourceId<Guid>(Value)
{
    /// <summary>Represents an unset identity.</summary>
    public static readonly StrategyId NotSet = new(Guid.Empty);

    /// <summary>Converts a <see cref="Guid"/> to an identity.</summary>
    /// <param name="value">The identifier to convert.</param>
    public static implicit operator StrategyId(Guid value) => new(value);
}
