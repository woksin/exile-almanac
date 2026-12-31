using ExileAlmanac.Market.Prices.Listing;
using ExileAlmanac.Vault.Savings.Starting;
using ExileAlmanac.Vault.Worth.Listing;

namespace ExileAlmanac.Vault.Savings.Measuring;

/// <summary>The part of the vault that counts towards a goal.</summary>
static class SavedWorth
{
    /// <summary>Values it now and at every count, split the way the Worth screen does.</summary>
    /// <param name="ledger">The vault's counts.</param>
    /// <param name="only">The items that count, or empty when everything does.</param>
    /// <param name="prices">The league's prices.</param>
    /// <returns>The worth, or null when the vault was never counted.</returns>
    internal static VaultWorth? Of(VaultLedger? ledger, SavedItem[] only, IEnumerable<PriceList> prices)
    {
        if (ledger is not { Counts.Length: > 0 })
            return null;

        var ids = only.Select(item => item.ItemId).ToHashSet(StringComparer.Ordinal);
        return VaultWorth.Value(
            ids.Count == 0 ? ledger : ledger with { Counts = [.. ledger.Counts.Select(count => count with { Items = [.. count.Items.Where(item => ids.Contains(item.ItemId))] })] },
            prices);
    }
}
