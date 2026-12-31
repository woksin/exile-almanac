using ExileAlmanac.Builds;

namespace ExileAlmanac.Specs.Builds.for_PobCode;

public class when_reading_an_export : Specification
{
    BuildSheet _build = null!;
    BuildSheet? _withoutHeader;

    void Because()
    {
        _build = PobCode.Read(PobExport.Code().Insert(40, "\r\n ")).Build!;
        _withoutHeader = PobCode.Read(PobExport.Code(header: false)).Build;
    }

    [Fact] void should_read_the_character() => (_build.Level, _build.Class, _build.Ascendancy).ShouldEqual((72, "Witch", string.Empty));
    [Fact] void should_read_a_code_without_the_zlib_header() => _withoutHeader!.Level.ShouldEqual(72);
    [Fact] void should_take_the_open_skill_set_without_removed_groups() => _build.Skills.Select(group => group.Skill).ShouldEqual(["Frost Bomb", "Comet"]);
    [Fact] void should_name_the_main_skill_after_its_active_gem() => _build.MainSkill.ShouldEqual("Comet");
    [Fact] void should_tell_supports_apart() => _build.Skills[1].Gems.Select(gem => gem.Support).ShouldEqual([true, false]);
    [Fact] void should_take_the_open_item_set_without_empty_slots() => _build.Items.Select(worn => worn.Slot).ShouldEqual(["Ring 1", "Helmet"]);
    [Fact] void should_read_an_item_without_bookkeeping() => _build.Items[0].Item.Lines.ShouldEqual(
        ["Requires: Level 60", "+29% to Cold Resistance", "+(80-90) to maximum Life (roll at 50%) (crafted)"]);
    [Fact] void should_keep_only_the_lines_of_the_selected_variant() => _build.Items[1].Item.Lines.ShouldEqual(["+20 to Spirit"]);
    [Fact] void should_take_the_open_tree() => _build.Passives.ShouldEqual([new(10, 0), new(20, 1), new(30, 0)]);
    [Fact] void should_leave_out_endless_numbers() => _build.Stats.ShouldEqual([new("Life", 1850), new("TotalDPS", 12345.5)]);
    [Fact] void should_read_notes_without_colour_codes() => _build.Notes.ShouldEqual("Swap boots at 75");
}
