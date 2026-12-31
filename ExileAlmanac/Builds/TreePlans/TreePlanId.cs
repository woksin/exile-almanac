namespace ExileAlmanac.Builds.TreePlans;

/// <summary>Identifies one kept plan for the passive tree.</summary>
/// <param name="Value">The underlying identifier.</param>
public record TreePlanId(Guid Value) : EventSourceId<Guid>(Value)
{
    /// <summary>Represents an unset identity.</summary>
    public static readonly TreePlanId NotSet = new(Guid.Empty);

    /// <summary>Converts from the underlying value.</summary>
    /// <param name="value">The value.</param>
    public static implicit operator TreePlanId(Guid value) => new(value);
}
