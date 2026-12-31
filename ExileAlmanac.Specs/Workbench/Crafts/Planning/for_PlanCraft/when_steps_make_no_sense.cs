using ExileAlmanac.Workbench.Crafts.Planning;

namespace ExileAlmanac.Specs.Workbench.Crafts.Planning.for_PlanCraft;

public class when_steps_make_no_sense : Specification
{
    [Theory]
    [InlineData("orb", 1, 25, 0, true)]
    [InlineData("orb", 1, 0, 3, true)]
    [InlineData("orb", 1, 25, 3, false)]
    [InlineData("orb", 1, 0, 0, false)]
    [InlineData("orb", 1, 101, 0, false)]
    [InlineData("orb", 0, 25, 0, false)]
    [InlineData("", 1, 25, 0, false)]
    void should_only_take_a_chance_or_a_number_of_tries(string item, int perTry, double percent, int tries, bool valid) =>
        new PlanCraftValidator().Validate(new PlanCraft(Guid.NewGuid(), "League", "A ring", 1, 0, [new(item, perTry, percent, tries)])).IsValid.ShouldEqual(valid);
}
