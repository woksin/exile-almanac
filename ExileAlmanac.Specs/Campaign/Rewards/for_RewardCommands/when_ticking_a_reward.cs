using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ExileAlmanac.Campaign.Rewards.Taking;
using ExileAlmanac.Journal.Characters;
using ExileAlmanac.Journal.Characters.Claiming;

namespace ExileAlmanac.Specs.Campaign.Rewards.for_RewardCommands;

public class when_ticking_a_reward : Specification
{
    static readonly CharacterName _character = "Wayfarer";

    [Theory]
    [InlineData("unknown-reward", null)]
    [InlineData("beira", "+10% to Cold Resistance")]
    [InlineData("tasalio", "invalid choice")]
    [InlineData("tasalio", null)]
    async Task should_refuse_invalid_rewards_or_choices(string reward, string? choice)
    {
        using var scenario = new CommandScenario<TakeCampaignReward>();
        scenario.Given.ForEventSource(_character).Events(new CharacterClaimed());
        (await scenario.Execute(new(_character, reward, choice), cancellationToken: TestContext.Current.CancellationToken)).IsSuccess.ShouldBeFalse();
        await scenario.ShouldNotHaveAppendedEvents();
    }

    [Fact]
    async Task should_refuse_an_unclaimed_character()
    {
        using var scenario = new CommandScenario<TakeCampaignReward>();
        (await scenario.Execute(new(_character, "beira", null), cancellationToken: TestContext.Current.CancellationToken)).IsSuccess.ShouldBeFalse();
        await scenario.ShouldNotHaveAppendedEvents();
    }

    [Theory]
    [InlineData("beira", null)]
    [InlineData("tasalio", "+5% to Cold Resistance")]
    async Task should_record_the_reward_on_the_character_stream(string reward, string? choice)
    {
        using var scenario = new CommandScenario<TakeCampaignReward>();
        scenario.Given.ForEventSource(_character).Events(new CharacterClaimed());
        (await scenario.Execute(new(_character, reward, choice), cancellationToken: TestContext.Current.CancellationToken)).IsSuccess.ShouldBeTrue();
        await scenario.ShouldHaveAppendedEvent<TakeCampaignReward, CampaignRewardTaken>(_character,
            taken => taken.RewardId.Value == reward && taken.Choice == (choice ?? ""));
    }
}
