using ExileAlmanac.Journal.Characters;
using ExileAlmanac.Journal.Characters.Listing;

namespace ExileAlmanac.Campaign.Rewards.Taking;

/// <summary>Ticks a permanent reward for one of your characters.</summary>
[Command]
public record TakeCampaignReward(CharacterName Character, RewardId RewardId, string? Choice)
{
    public Result<CampaignRewardTaken, ValidationResult> Handle(ClaimedCharacter? claim) => claim is { Released: false }
        ? new CampaignRewardTaken(RewardId, Choice ?? string.Empty)
        : ValidationResult.Error("This is not one of your characters.", [nameof(Character)]);
}

public class TakeCampaignRewardValidator : CommandValidator<TakeCampaignReward>
{
    public TakeCampaignRewardValidator()
    {
        RuleFor(command => command.Character).NotNull().WithMessage("Choose one of your characters.");
        RuleFor(command => command.RewardId).Must(id => RewardCatalog.Find(id) is not null).WithMessage("Choose a reward from the checklist.");
        RuleFor(command => command.Choice).Must((command, choice) => RewardCatalog.Find(command.RewardId)?.Allows(choice) is not false)
            .WithMessage("Choose one of the options listed for this reward.");
    }
}

/// <summary>The player took a permanent reward. Choice is empty for fixed rewards.</summary>
[EventType("campaign-reward-taken")]
public record CampaignRewardTaken(RewardId RewardId, string Choice);
