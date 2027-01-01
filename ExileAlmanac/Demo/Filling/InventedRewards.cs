using ExileAlmanac.Campaign.Rewards.Taking;

namespace ExileAlmanac.Demo.Filling;

/// <summary>The campaign rewards the invented player ticked. What is left out stays open, so the checklist has something to say.</summary>
static class InventedRewards
{
    /// <summary>Gets the ticks for both characters.</summary>
    public static IEnumerable<TakeCampaignReward> Ticks =>
    [
        .. Character(InventedLog.First, [.. _plain, ("blind-beast", null), ("king-in-the-mists", null)]),
        .. Character(InventedLog.Second, [
            .. _plain,
            ("king-in-the-mists", null), ("ignagduk", null), ("waterwheel", null),
            ("valley-relics", "+1 Charm Slot and 30% increased Charm Effect Duration"),
            ("tawhoa", "+5% to Lightning Resistance"), ("tasalio", "+5% to Cold Resistance"), ("ngamahu", "+5% to Fire Resistance")])
    ];

    static readonly (string Reward, string? Choice)[] _plain =
        [("beira", null), ("candlemass", null), ("sisters-of-garukhan", null), ("blackjaw", null), ("navali", null), ("blighted-revulsion", null)];

    static IEnumerable<TakeCampaignReward> Character(string name, (string Reward, string? Choice)[] taken) =>
        taken.Select(one => new TakeCampaignReward(name, one.Reward, one.Choice));
}
