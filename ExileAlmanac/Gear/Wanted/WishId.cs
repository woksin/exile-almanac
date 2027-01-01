namespace ExileAlmanac.Gear.Wanted;

/// <summary>Identifies one wish for an item.</summary>
public record WishId(Guid Value) : EventSourceId<Guid>(Value)
{
    /// <summary>An unset identity.</summary>
    public static readonly WishId NotSet = new(Guid.Empty);

    /// <summary>Converts an identifier into a wish identity.</summary>
    public static implicit operator WishId(Guid value) => new(value);
}
