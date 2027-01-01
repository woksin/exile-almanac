using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ExileAlmanac.Gear.Notebook;
using ExileAlmanac.Gear.Wanted;
using ExileAlmanac.Gear.Wanted.Checking;
using ExileAlmanac.Gear.Wanted.Listing;
using ExileAlmanac.Gear.Wanted.Wanting;
using ExileAlmanac.Journal.Characters.Listing;
using NSubstitute;

namespace ExileAlmanac.Specs.Gear.Wanted.Checking.for_CheckWantedItem;

public class when_a_wish_requires_weapon_damage : Specification
{
    const string _spear = "Physical Damage: 2-4 (augmented)|Cold Damage: 10-20 (cold)|Chaos Damage: 5-9|Attacks per Second: 1.40";

    [Theory]
    [InlineData(DamageKind.Physical, 4.2, _spear, 4.2, true)]
    [InlineData(DamageKind.Physical, 5, _spear, 4.2, false)]
    [InlineData(DamageKind.Elemental, 21, _spear, 21d, true)]
    [InlineData(DamageKind.Elemental, 22, _spear, 21d, false)]
    [InlineData(DamageKind.Total, 35, _spear, 35d, true)]
    [InlineData(DamageKind.Total, 36, _spear, 35d, false)]
    [InlineData(DamageKind.Total, 0, "Adds 10 to 20 Cold Damage to Spells", null, false)]
    async Task should_check_the_requested_damage(DamageKind kind, double minimum, string properties, double? value, bool meets)
    {
        var details = new WishDetails("Better spear", "Spears", "", [], null, "", new(kind, minimum));
        var match = await Check(details, properties);
        match.Damage!.Value.ShouldEqual(value);
        match.Meets.ShouldEqual(meets);
    }

    [Fact]
    async Task should_check_an_old_wish_without_a_damage_requirement()
    {
        const string recorded = """
            {"details":{"name":"Better spear","itemClass":"Spears","character":"","modifiers":[],"budgetDivine":null,"reason":""},"wantedAt":"2026-03-10T11:00:00Z"}
            """;
        var old = JsonSerializer.Deserialize<ItemWanted>(recorded, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        var match = await Check(old.Details, "Adds 5 to 10 Physical Damage");
        match.Damage.ShouldBeNull();
        match.Meets.ShouldBeTrue();
    }

    static async Task<WishMatch> Check(WishDetails details, string properties)
    {
        var models = Substitute.For<IReadModels>();
        WantedItem wish = new(Guid.NewGuid(), details, default, null, "", null);
        models.GetInstances<WantedItem>().Returns([wish]);
        models.GetInstances<NotebookItem>().Returns([]);
        models.GetInstances<ClaimedCharacter>().Returns([]);
        var check = await new CheckWantedItem(Items.Text("Spears", "Pine Point", properties.Split('|'))).Handle(models);
        return check.Wishes.Single();
    }
}
