namespace ExileAlmanac.Workbench.Crafts;

/// <summary>Identifies one crafting project.</summary>
/// <param name="Value">The underlying identifier.</param>
public record CraftId(Guid Value) : EventSourceId<Guid>(Value)
{
    /// <summary>Represents an unset identity.</summary>
    public static readonly CraftId NotSet = new(Guid.Empty);

    /// <summary>Converts a <see cref="Guid"/> to an identity.</summary>
    /// <param name="value">The identifier to convert.</param>
    public static implicit operator CraftId(Guid value) => new(value);
}
