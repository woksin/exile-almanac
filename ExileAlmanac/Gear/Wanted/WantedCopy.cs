using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Gear.Wanted;

/// <summary>Reads the one item a player can check or mark as found.</summary>
internal static class WantedCopy
{
    internal static ItemText? Parse(string? text) =>
        text is { Length: <= ItemText.MaximumLength } && ItemText.ParseAll(text) is [var item] ? item : null;
}
