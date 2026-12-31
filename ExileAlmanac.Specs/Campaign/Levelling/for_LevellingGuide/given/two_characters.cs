using ExileAlmanac.Campaign.Levelling.Guiding;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Specs.Campaign.Levelling.for_LevellingGuide.given;

public class two_characters : Specification
{
    protected static readonly Area _coast = new("G1_1", "Coast", 1, 1, AreaKind.Campaign);
    protected static readonly Area _woods = new("G1_2", "Woods", 1, 2, AreaKind.Campaign);
    protected static readonly Area _crypt = new("G1_3", "Crypt", 1, 3, AreaKind.Campaign);
    protected static readonly Area _vale = new("G1_4", "Vale", 1, 4, AreaKind.Campaign);
    protected static readonly Area _cave = new("G1_5", "Cave", 1, 5, AreaKind.Campaign);
    protected static readonly Area _town = new("G1_town", "Town", 1, 1, AreaKind.Town);
    protected static readonly Area _map = new("MapTest", "Test Map", 0, 65, AreaKind.Map);
    static readonly DateTimeOffset _start = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

    protected static LevellingGuide Guide(params IEnumerable<Visit>[] characters) => LevellingGuide.Build([.. characters.SelectMany(visits => visits)], []).Single();

    protected static IEnumerable<Visit> Play(string character, int day, params Stay[] stays)
    {
        var at = _start.AddDays(day);
        var level = 1;
        foreach (var stay in stays)
        {
            LevelGained[] levels = [.. Enumerable.Range(level + 1, stay.Levels).Select(gained => new LevelGained(gained, "Witch", at))];
            level += stay.Levels;
            yield return new(
                PlaySessionId.For(_start.AddDays(day)), stay.Area, stay.Area.Level, 1, at, at.AddMinutes(stay.Minutes), character, false, level,
                [.. Enumerable.Repeat(at, stay.Deaths)], levels, stay.Rewards ?? []);
            at = at.AddMinutes(stay.Minutes);
        }
    }

    protected record Stay(Area Area, int Minutes, int Levels = 0, int Deaths = 0, string[]? Rewards = null);
}
