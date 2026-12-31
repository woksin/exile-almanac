using ExileAlmanac.Keeping.Unread;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Specs.Keeping.for_UnreadLines;

public class when_copying_for_a_bug_report : Specification
{
    UnreadLine[] _lines = [];

    void Because() => _lines =
    [
        .. UnreadLine.Build(
            [
                new("Rings", "Rare", "Dread Loop", "Ruby Ring", 80, 1, ["A line nobody knows", "Kept for Somewitch", "Once the pride of DREAD LOOP", "Corrupted"]),
                new("Rings", "Rare", "Grim Band", "Ruby Ring", 80, 1, ["A line nobody knows"])
            ],
            ["SomeWitch"])
    ];

    [Fact] void should_hold_no_character_or_item_names() => _lines.Select(line => line.Text).ShouldContainOnly("A line nobody knows");
    [Fact] void should_say_how_often() => _lines[0].Count.ShouldEqual(2);
}
