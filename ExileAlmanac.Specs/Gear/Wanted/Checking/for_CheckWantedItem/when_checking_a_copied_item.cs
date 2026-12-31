using Cratis.Chronicle.ReadModels;
using ExileAlmanac.Gear.Notebook;
using ExileAlmanac.Gear.Wanted;
using ExileAlmanac.Gear.Wanted.Checking;
using ExileAlmanac.Gear.Wanted.Listing;
using ExileAlmanac.Journal.Characters.Listing;
using NSubstitute;

namespace ExileAlmanac.Specs.Gear.Wanted.Checking.for_CheckWantedItem;

public class when_checking_a_copied_item : Specification
{
    [Theory]
    [InlineData("RINGS", "+38(35-40)% to cold resistance", true, true, true, 0d)]
    [InlineData("Rings", "+38% to Fire Resistance", true, false, true, null)]
    [InlineData("Rings", "+27% to Cold Resistance", true, false, true, 8d)]
    [InlineData("Rings", "+38% to Fire Resistance", false, true, true, null)]
    [InlineData("Boots", "+38% to Cold Resistance", true, false, false, null)]
    async Task should_say_if_it_meets_the_wish(string itemClass, string line, bool required, bool meets, bool rightClass, double? shortBy)
    {
        var models = Substitute.For<IReadModels>();
        var details = new WishDetails("Winter ring", "Rings", "", [new("#% to Cold Resistance", 35, required)], null, "");
        WantedItem wish = new(Guid.NewGuid(), details, default, null, "", null);
        models.GetInstances<WantedItem>().Returns([wish, wish with { Id = Guid.NewGuid(), ClosedAt = DateTimeOffset.UnixEpoch }]);
        models.GetInstances<NotebookItem>().Returns([]);
        models.GetInstances<ClaimedCharacter>().Returns([]);
        var copied = $"Item Class: {itemClass}\nRarity: Rare\nDoom Whorl\nSapphire Ring\n--------\n{line}";

        var check = await new CheckWantedItem(copied).Handle(models);

        var match = check.Wishes.Single();
        match.Id.ShouldEqual(wish.Id);
        match.Meets.ShouldEqual(meets);
        match.RightClass.ShouldEqual(rightClass);
        if (rightClass)
        {
            match.Modifiers.Single().ShortBy.ShouldEqual(shortBy);
            match.Modifiers.Single().Line.ShouldEqual(line.Contains("Cold", StringComparison.OrdinalIgnoreCase) ? line.Replace("(35-40)", "", StringComparison.Ordinal) : "");
        }
    }
}
