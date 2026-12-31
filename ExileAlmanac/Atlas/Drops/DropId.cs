namespace ExileAlmanac.Atlas.Drops;

/// <summary>Identifies one logged drop.</summary>
/// <param name="Value">The underlying identifier.</param>
public record DropId(Guid Value) : EventSourceId<Guid>(Value)
{
    /// <summary>Represents an unset identity.</summary>
    public static readonly DropId NotSet = new(Guid.Empty);

    /// <summary>Converts a <see cref="Guid"/> to an identity.</summary>
    /// <param name="value">The identifier to convert.</param>
    public static implicit operator DropId(Guid value) => new(value);
}

/// <summary>Identifies the one drop log on this machine.</summary>
/// <param name="Value">The underlying identifier.</param>
public record DropLogId(string Value) : EventSourceId<string>(Value)
{
    /// <summary>The drop log on this machine.</summary>
    public static readonly DropLogId ThisMachine = new("drop-log");
}
