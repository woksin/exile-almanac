namespace ExileAlmanac.Journal.Plans;

/// <summary>Identifies one session plan.</summary>
/// <param name="Value">The underlying identifier.</param>
public record PlanId(Guid Value) : EventSourceId<Guid>(Value)
{
    /// <summary>Represents an unset identity.</summary>
    public static readonly PlanId NotSet = new(Guid.Empty);

    /// <summary>Converts a <see cref="Guid"/> to an identity.</summary>
    /// <param name="value">The identifier to convert.</param>
    public static implicit operator PlanId(Guid value) => new(value);
}
