namespace ExileAlmanac.Vault.Savings;

/// <summary>Identifies one thing the player saves for.</summary>
/// <param name="Value">The underlying identifier.</param>
public record SavingId(Guid Value) : EventSourceId<Guid>(Value)
{
    /// <summary>Represents an unset identity.</summary>
    public static readonly SavingId NotSet = new(Guid.Empty);

    /// <summary>Converts a <see cref="Guid"/> to an identity.</summary>
    /// <param name="value">The identifier to convert.</param>
    public static implicit operator SavingId(Guid value) => new(value);
}
