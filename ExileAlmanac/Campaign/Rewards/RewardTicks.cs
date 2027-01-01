using ExileAlmanac.Campaign.Rewards.Taking;
using ExileAlmanac.Campaign.Rewards.TakingBack;
using ExileAlmanac.Journal.Characters;

namespace ExileAlmanac.Campaign.Rewards;

/// <summary>What the player has ticked for this character, apart from the game log.</summary>
[ReadModel]
public record RewardTicks(CharacterName Id, CampaignRewardTaken[] Taken)
{
    public static RewardTicks Reduce(CampaignRewardTaken taken, RewardTicks? current, EventContext context) =>
        new(context.EventSourceId.Value, [.. Without(current, taken.RewardId), taken]);

    public static RewardTicks? Reduce(CampaignRewardTakenBack takenBack, RewardTicks? current) =>
        current is null ? null : current with { Taken = [.. Without(current, takenBack.RewardId)] };

    static IEnumerable<CampaignRewardTaken> Without(RewardTicks? current, RewardId rewardId) =>
        (current?.Taken ?? []).Where(tick => tick.RewardId != rewardId);
}
