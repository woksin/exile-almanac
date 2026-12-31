using ExileAlmanac.Vault.Savings;
using ExileAlmanac.Vault.Savings.Finishing;
using ExileAlmanac.Vault.Savings.GivingUp;
using ExileAlmanac.Vault.Savings.Listing;

namespace ExileAlmanac.Specs.Vault.Savings.Finishing.for_FinishSaving;

public class when_the_goal_is_over : Specification
{
    static readonly SavingId _id = Guid.NewGuid();
    static readonly Saving _underway = new(_id, "League", string.Empty, "A staff", 1, 40, [], null, SavingState.Underway, DateTimeOffset.UnixEpoch, null, null);

    [Theory]
    [InlineData(SavingState.Underway, true)]
    [InlineData(SavingState.Finished, false)]
    [InlineData(SavingState.GivenUp, false)]
    public void should_only_close_one_that_is_underway(SavingState state, bool accepted)
    {
        var saving = _underway with { State = state };
        new FinishSaving(_id, null).Handle(saving, TimeProvider.System).IsSuccess.ShouldEqual(accepted);
        new GiveUpSaving(_id).Handle(saving, TimeProvider.System).IsSuccess.ShouldEqual(accepted);
    }
}
