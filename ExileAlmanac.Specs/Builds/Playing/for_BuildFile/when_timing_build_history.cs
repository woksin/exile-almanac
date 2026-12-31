using System.Text.Json;
using ExileAlmanac.Builds;
using ExileAlmanac.Builds.Listing;
using ExileAlmanac.Builds.Playing;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Specs.Builds.Playing.for_BuildFile;

public class when_timing_build_history
{
    const string Earthquake = "Metadata/Items/Gems/SkillGemEarthquake";
    const string FistOfWar = "Metadata/Items/Gems/SupportGemFistOfWar";
    static readonly DateTimeOffset _start = new(2026, 12, 11, 20, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(10, 20, 30, 0)]
    [InlineData(20, 20, 20, 0)]
    [InlineData(0, 20, 30, 1)]
    [InlineData(0, 0, 0, 4)]
    public void should_use_the_logged_levels_and_keep_the_latest_stretch(int first, int second, int third, int untimed)
    {
        var firstVersion = Version(0, [new(4, 0), new(35426, 0)], [Skill(false)]);
        var secondVersion = Version(1, [new(35426, 0)], []);
        var thirdVersion = Version(2, [new(35426, 0), new(4, 2), new(59372, 0)], [Skill(true)]);
        // The additional node was only in the first version; the logged levels need not match the code's level.
        firstVersion = firstVersion with { Build = firstVersion.Build with { Passives = [.. firstVersion.Build.Passives, new(32534, 0)] } };
        LevelGained[] levels = [.. new[] { first, second, third }.Select((level, index) => new LevelGained(level, "Warrior", _start.AddMinutes(index))).Where(level => level.Level > 0)];
        var visit = new Visit(PlaySessionId.For(_start), new("Trial", "Trial", 0, 1, AreaKind.Campaign), 1, 1, _start, _start.AddMinutes(3), "Wayfarer", false, third, [], levels, []);

        var file = PlannerFile.ForCharacter("Wayfarer", [thirdVersion, firstVersion, secondVersion], [visit]).Single();

        using var document = JsonDocument.Parse(file.Json);
        var root = document.RootElement;
        var passives = root.GetProperty("passives").EnumerateArray().ToDictionary(passive => passive.GetProperty("id").GetString()!);
        var skill = root.GetProperty("skills").EnumerateArray().Single();
        Interval(passives["AscendancyWarrior1Start"]).ShouldEqual(first == 0 ? [] : new[] { first, second });
        Interval(passives["strength89"]).ShouldEqual([]);
        Interval(passives["lightning14"]).ShouldEqual(third == 0 ? [] : new[] { third, 100 });
        passives["lightning14"].GetProperty("weapon_set").GetInt32().ShouldEqual(2);
        Interval(skill).ShouldEqual(third == 0 ? [] : new[] { third, 100 });
        skill.GetProperty("support_skills")[0].GetProperty("id").GetString().ShouldEqual(FistOfWar);
        file.Notes.UntimedEntries.ShouldEqual(untimed);
    }

    static int[] Interval(JsonElement entry) => entry.TryGetProperty("level_interval", out var range) ? [.. range.EnumerateArray().Select(value => value.GetInt32())] : [];

    static BuildVersion Version(int minute, AllocatedPassive[] passives, GemGroup[] skills) => new(Guid.NewGuid(), "Wayfarer",
        new(79, "Warrior", "Titan", "Earthquake", skills, [], 0, "0_4", passives, string.Empty, []), string.Empty, string.Empty, _start.AddMinutes(minute), _start);

    static GemGroup Skill(bool support)
    {
        LinkedGem active = new("Earthquake", 1, 0, true, false) { BaseItemId = Earthquake };
        return new("Earthquake", true, support ? [active, new("Fist of War", 1, 0, true, true) { BaseItemId = FistOfWar }] : [active]);
    }
}
