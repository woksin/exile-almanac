using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ExileAlmanac.Campaign.Rewards.Taking;
using ExileAlmanac.Campaign.Rewards.TakingBack;
using ExileAlmanac.Journal.Characters;
using ExileAlmanac.Journal.Characters.Claiming;
using ExileAlmanac.Journal.Characters.Releasing;

namespace ExileAlmanac.Specs.Campaign.Rewards.for_RewardCommands;

public class when_taking_a_tick_back : Specification
{
    static readonly CharacterName _character = "Wayfarer";

    [Fact]
    async Task should_record_the_undo_on_the_character_stream()
    {
        using var scenario = new CommandScenario<TakeBackCampaignReward>();
        scenario.Given.ForEventSource(_character).Events(new CharacterClaimed(), new CampaignRewardTaken("beira", ""));
        (await scenario.Execute(new(_character, "beira"), cancellationToken: TestContext.Current.CancellationToken)).IsSuccess.ShouldBeTrue();
        await scenario.ShouldHaveAppendedEvent<TakeBackCampaignReward, CampaignRewardTakenBack>(_character, undone => undone.RewardId.Value == "beira");
    }

    [Theory]
    [InlineData("unknown-reward", false, false)]
    [InlineData("beira", false, false)]
    [InlineData("beira", true, false)]
    [InlineData("beira", false, true)]
    async Task should_refuse_ticks_that_cannot_be_undone(string reward, bool alreadyUndone, bool released)
    {
        using var scenario = new CommandScenario<TakeBackCampaignReward>();
        var events = new List<object> { new CharacterClaimed(), new CampaignRewardTaken(alreadyUndone || released ? "beira" : "crowbell", "") };
        if (alreadyUndone) events.Add(new CampaignRewardTakenBack("beira"));
        if (released) events.Add(new CharacterReleased());
        scenario.Given.ForEventSource(_character).Events([.. events]);
        (await scenario.Execute(new(_character, reward), cancellationToken: TestContext.Current.CancellationToken)).IsSuccess.ShouldBeFalse();
        await scenario.ShouldNotHaveAppendedEvents();
    }
}
