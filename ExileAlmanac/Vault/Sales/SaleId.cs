namespace ExileAlmanac.Vault.Sales;

/// <summary>Identifies one item offered for sale.</summary>
/// <param name="Value">The underlying identifier.</param>
public record SaleId(Guid Value) : EventSourceId<Guid>(Value)
{
    /// <summary>Represents an unset identity.</summary>
    public static readonly SaleId NotSet = new(Guid.Empty);

    /// <summary>Converts a <see cref="Guid"/> to an identity.</summary>
    /// <param name="value">The identifier to convert.</param>
    public static implicit operator SaleId(Guid value) => new(value);
}
