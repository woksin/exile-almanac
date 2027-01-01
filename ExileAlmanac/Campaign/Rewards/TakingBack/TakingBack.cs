using ExileAlmanac.Journal.Characters;
using ExileAlmanac.Journal.Characters.Listing;

namespace ExileAlmanac.Campaign.Rewards.TakingBack;

/// <summary>Removes your tick from a reward, leaving any evidence from the log.</summary>
[Command]
public record TakeBackCampaignReward(CharacterName Character, RewardId RewardId)
{
    public Result<CampaignRewardTakenBack, ValidationResult> Handle(ClaimedCharacter? claim, RewardTicks? ticks)
    {
        if (claim is not { Released: false })
            return ValidationResult.Error("This is not one of your characters.", [nameof(Character)]);
        if (ticks?.Taken.Any(tick => tick.RewardId == RewardId) is not true)
            return ValidationResult.Error("You have not ticked this reward.", [nameof(RewardId)]);
        return new CampaignRewardTakenBack(RewardId);
    }
}

public class TakeBackCampaignRewardValidator : CommandValidator<TakeBackCampaignReward>
{
    public TakeBackCampaignRewardValidator()
    {
        RuleFor(command => command.Character).NotNull().WithMessage("Choose one of your characters.");
        RuleFor(command => command.RewardId).Must(id => RewardCatalog.Find(id) is not null).WithMessage("Choose a reward from the checklist.");
    }
}

[EventType("campaign-reward-taken-back")]
public record CampaignRewardTakenBack(RewardId RewardId);
