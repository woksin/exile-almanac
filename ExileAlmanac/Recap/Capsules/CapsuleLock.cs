using ExileAlmanac.Market.Watches;

namespace ExileAlmanac.Recap.Capsules;

/// <summary>What opens a capsule.</summary>
public enum CapsuleKey
{
    Unknown = 0,
    Date = 1,
    Level = 2,
    Price = 3
}

/// <summary>What a capsule waits for. Only the parts its key needs are filled in, the league aside.</summary>
/// <param name="Key">What opens it.</param>
/// <param name="OpensAt">The date.</param>
/// <param name="Character">The character that has to reach the level.</param>
/// <param name="Level">The level.</param>
/// <param name="League">The league followed when it was sealed, or empty.</param>
/// <param name="ItemId">The item whose price is waited for.</param>
/// <param name="ItemName">Its name.</param>
/// <param name="Direction">Which way the price has to go.</param>
/// <param name="Price">The price, in Divine Orbs; in Exalted Orbs for the Divine Orb itself.</param>
public record CapsuleLock(
    CapsuleKey Key, DateTimeOffset? OpensAt, string Character, int Level, string League, string ItemId, string ItemName, PriceDirection Direction, double Price)
{
    internal bool IsReachedBy(double price) => price > 0 && (Direction == PriceDirection.AtMost ? price <= Price : price >= Price);
}
