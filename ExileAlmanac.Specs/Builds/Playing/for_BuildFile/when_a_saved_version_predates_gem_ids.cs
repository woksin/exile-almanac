using System.Text.Json;
using ExileAlmanac.Builds;
using ExileAlmanac.Builds.Listing;
using ExileAlmanac.Builds.Playing;

namespace ExileAlmanac.Specs.Builds.Playing.for_BuildFile;

public class when_a_saved_version_predates_gem_ids : Specification
{
    BuildVersion _version = null!;
    BuildFile _file = null!;
    JsonElement _build;

    void Establish()
    {
        var code = PobExport.Code("""
            <PathOfBuilding2>
              <Build level="56" className="Warrior" ascendClassName="Titan" />
              <Tree><Spec nodes="35426,2147483647"><WeaponSet2 nodes="35426"/></Spec></Tree>
              <Skills>
                <Skill><Gem nameSpec="Earthquake" gemId="Metadata/Items/Gems/SkillGemEarthquake" />
                       <Gem nameSpec="Fist of War" gemId="Metadata/Items/Gems/SupportGemFistOfWar" /></Skill>
                <Skill><Gem nameSpec="Cast on Critical" gemId="Metadata/Items/Gems/SkillGemCastOnCritical" />
                       <Gem nameSpec="Earthquake" gemId="Metadata/Items/Gems/SkillGemEarthquake" /></Skill>
              </Skills>
            </PathOfBuilding2>
            """);
        var sheet = PobCode.Read(code).Build!;
        var legacy = sheet with
        {
            Skills = [.. sheet.Skills.Select(group => group with { Gems = [.. group.Gems.Select(gem => gem with { BaseItemId = null })] })],
            Items = [new("Helmet", new("", "Rare", "^7<red>{Trial Helm}", "Felt Cap", 55, 1, ["+65 to maximum {Life}", "Requires: Level 55"]))]
        };
        _version = new(Guid.Empty, "CON<>:/\\?", legacy, code, string.Empty, DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch);
    }

    void Because()
    {
        _file = PlannerFile.Write([_version], [], whole: false);
        using var json = JsonDocument.Parse(_file.Json);
        _build = json.RootElement.Clone();
    }

    [Fact] void should_write_only_the_known_passive_with_its_weapon_set() => (
        _build.GetProperty("passives").EnumerateArray().Single().GetProperty("id").GetString(),
        _build.GetProperty("passives")[0].GetProperty("weapon_set").GetInt32(), _file.Notes.PassivesLeftOut).ShouldEqual(("strength89", 2, 1));

    [Fact] void should_recover_the_link_but_leave_out_the_meta_group() => (
        _build.GetProperty("skills").EnumerateArray().Single().GetProperty("id").GetString(),
        _build.GetProperty("skills")[0].GetProperty("support_skills").EnumerateArray().Single().GetProperty("id").GetString(),
        _file.Notes.MetaGems, _file.Notes.UnlinkedGems).ShouldEqual(("Metadata/Items/Gems/SkillGemEarthquake", "Metadata/Items/Gems/SupportGemFistOfWar", 1, 1));

    [Fact] void should_write_a_plain_text_item_hint() => (
        _build.GetProperty("inventory_slots").EnumerateArray().Single().GetProperty("inventory_id").GetString(),
        _build.GetProperty("inventory_slots")[0].GetProperty("additional_text").GetString()).ShouldEqual(("Helm1", "red Trial Helm, Felt Cap\n+65 to maximum Life"));

    [Fact] void should_give_the_download_a_windows_safe_name() =>
        _file.FileName.ShouldEqual("exile-almanac-CON-version-00000000000000000000000000000000.build");
}
