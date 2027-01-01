using System.Globalization;
using System.Text.RegularExpressions;
using ExileAlmanac.Campaign.Rewards;
using ExileAlmanac.Journal.Areas;

namespace ExileAlmanac.Demo.Filling;

/// <summary>
/// Makes up a <c>Client.txt</c> with two characters and about five weeks of play. Every name, time and seed is invented;
/// only the line shapes and area codes follow the game. The same moment always gives the same log.
/// </summary>
public sealed partial class InventedLog
{
    /// <summary>The character played first.</summary>
    public const string First = "BrannAshveil";

    /// <summary>The character played now.</summary>
    public const string Second = "IsoldeFrostwake";

    const string Hideout = "HideoutSummit";
    const string Monolith = "MapUberBoss_Monolith";
    const string FallenStar = "MapUberBoss_FallenStar";
    const string TimeFormat = "yyyy/MM/dd HH:mm:ss";

    static readonly Area[] _campaign =
    [
        .. AreaCatalog.All.Where(area => area.Kind == AreaKind.Campaign && CampaignCode().IsMatch(area.Code))
            .OrderBy(area => string.Join('.', Digits().Matches(area.Code).Select(part => part.Value.PadLeft(4, '0'))), StringComparer.Ordinal)
            .ThenBy(area => area.Code, StringComparer.Ordinal)
    ];

    static readonly Dictionary<int, string> _towns = AreaCatalog.All.Where(area => TownCode().IsMatch(area.Code))
        .GroupBy(area => area.Act).ToDictionary(act => act.Key, act => act.Select(area => area.Code).Order(StringComparer.Ordinal).First());

    static readonly string[] _maps =
    [
        "MapRiverside", "MapSavanna", "MapBurialBog", "MapCreek", "MapBloodwood", "MapSteppe", "MapHeadland",
        "MapVaalCity", "MapMire", "MapWoodland", "MapCrypt", "MapForge", "MapSteamingSprings", "MapRustbowl"
    ];

    static readonly Dictionary<int, string> _rewards = new()
    {
        [6] = "2 Passive Skill Points", [13] = "2 Weapon Set Passive Skill Points", [21] = "2 Passive Skill Points",
        [33] = "2 Weapon Set Passive Skill Points", [45] = "2 Passive Skill Points", [58] = "2 Weapon Set Passive Skill Points"
    };

    // Days ago, then each arena with its stays: how many seconds, and whether it ended in a death.
    static readonly (int DaysAgo, (string Arena, (int Seconds, bool Died)[] Stays)[] Tries)[] _bossMornings =
    [
        (6, [(Monolith, [(48, true)]), (Monolith, [(95, true), (71, true)])]),
        (5, [(Monolith, [(130, true)]), (Monolith, [(156, true), (88, true)])]),
        (3, [(Monolith, [(204, true)]), (FallenStar, [(64, true)]), (Monolith, [(388, false)])]),
        (2, [(Monolith, [(241, true)]), (FallenStar, [(112, true), (90, true)])]),
        (1, [(Monolith, [(327, false)])])
    ];

    readonly DateTime _now;
    readonly bool _rewardPairs;
    readonly Random _dice;
    readonly List<(DateTime At, string Line)> _lines = [];
    DateTime _at;

    InventedLog(DateTime now, int seed, bool rewardPairs)
    {
        _now = now;
        _rewardPairs = rewardPairs;
        _dice = new(seed);
    }

    /// <summary>Writes the log.</summary>
    /// <param name="now">The local time the play leads up to.</param>
    /// <param name="seed">Another number gives other play.</param>
    /// <param name="rewardPairs">Use patch 1.0 reward lines. Older demos keep their original log.</param>
    /// <returns>The lines, oldest first.</returns>
    public static string[] Write(DateTime now, int seed = 2, bool rewardPairs = true)
    {
        var log = new InventedLog(now, seed, rewardPairs);
        log.Play();
        return [.. InventedClicks.AddTo([.. log._lines.Where(line => line.At <= now).OrderBy(line => line.At).Select(line => line.Line)])];
    }

    [GeneratedRegex(@"^G[1-6](_\d+)+[ab]?$")]
    private static partial Regex CampaignCode();

    [GeneratedRegex(@"^G\d_town$", RegexOptions.IgnoreCase)]
    private static partial Regex TownCode();

    [GeneratedRegex(@"\d+")]
    private static partial Regex Digits();

    void Play()
    {
        var first = new Exile(First, "Warrior", "Titan", 1.0, 0.07);
        var second = new Exile(Second, "Sorceress", "Stormweaver", 0.72, 0.11);

        for (var daysAgo = 37; daysAgo >= 0; daysAgo--)
        {
            if (daysAgo % 7 == 3)
                continue;
            var exile = daysAgo > 14 || daysAgo % 4 == 0 ? first : second;
            if (_now.AddDays(-daysAgo).DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                Sit(exile, daysAgo, 11, Between(2, 3.5));
            Sit(exile, daysAgo, 19, Between(1.6, 4.2));
        }

        foreach (var (daysAgo, tries) in _bossMornings)
            TryBosses(daysAgo, tries);

        // The sitting that is still going on.
        Open(_now.AddMinutes(-48));
        PlayOn(second, _now.AddMinutes(-6));
    }

    /// <summary>One sitting. Skipped when it could run into the one that is still going on.</summary>
    void Sit(Exile exile, int daysAgo, int hour, double hours)
    {
        var start = _now.Date.AddDays(-daysAgo).AddHours(hour).AddMinutes(_dice.Next(51)).AddSeconds(_dice.Next(60));
        var end = start.AddHours(hours);
        if (end > _now.AddMinutes(-90))
            return;
        Open(start);
        PlayOn(exile, end);
    }

    void PlayOn(Exile exile, DateTime until)
    {
        Pass(40, 90);
        PlayCampaign(exile, until);
        if (exile.Step >= _campaign.Length)
            PlayMaps(exile, until);
    }

    void PlayCampaign(Exile exile, DateTime until)
    {
        for (; exile.Step < _campaign.Length && _at < until; exile.Step++)
        {
            var area = _campaign[exile.Step];
            // Leave a side area unvisited for the newer character.
            if (_rewardPairs && exile.Name == Second && area.Code == "G1_13_1")
                continue;
            var seed = Seed();
            Enter(area.Code, area.Level, seed);
            Pass((int)(170 * exile.Pace), (int)(560 * exile.Pace));
            for (var goal = Math.Min(65, area.Level + 1); exile.Level < goal; Pass(10, 70))
                LevelUp(exile);
            if (Chance(exile.Danger))
            {
                Die(exile);
                Pass(5, 15);
                Enter(area.Code, area.Level, seed);
                Pass(60, 200);
            }
            if (_rewardPairs && RewardCatalog.All.Any(reward => reward.Points && reward.Area == area.Code))
            {
                Say($": You have received {RewardCatalog.PassivePoints}.");
                Say($": You have received {RewardCatalog.WeaponSetPoints}.");
            }
            else if (!_rewardPairs && _rewards.TryGetValue(exile.Step, out var reward))
                Say($": You have received {reward}.");
            if (Chance(0.3) && _towns.TryGetValue(area.Act, out var town))
            {
                Enter(town, area.Level);
                Pass(40, 260);
            }
        }
    }

    void PlayMaps(Exile exile, DateTime until)
    {
        while (_at < until)
        {
            Enter(Hideout, 65);
            Pass(35, 240);
            var (map, level, seed) = (_maps[_dice.Next(_maps.Length)], _dice.Next(67, 81), Seed());
            Enter(map, level, seed);
            Pass(110, 300);
            if (Chance(0.35))
            {
                Enter(Hideout, 65);
                Pass(20, 70);
                Enter(map, level, seed);
            }
            Pass(60, 260);
            if (Chance(exile.Danger))
            {
                Die(exile);
                Pass(5, 10);
            }
            else if (exile.Level < 93 && Chance(Math.Max(0.06, (96 - exile.Level) / 45d)))
            {
                LevelUp(exile);
            }
        }
        Enter(Hideout, 65);
        Pass(30, 90);
    }

    void TryBosses(int daysAgo, (string Arena, (int Seconds, bool Died)[] Stays)[] tries)
    {
        Open(_now.Date.AddDays(-daysAgo).AddHours(8).AddMinutes(10));
        _at = _at.AddSeconds(60);
        foreach (var (arena, stays) in tries)
        {
            var seed = Seed();
            foreach (var (seconds, died) in stays)
            {
                Enter(Hideout, 65);
                Pass(40, 150);
                Enter(arena, 80, seed);
                _at = _at.AddSeconds(seconds);
                if (!died)
                    continue;
                Say($": {Second} has been slain.");
                _at = _at.AddSeconds(6);
            }
        }
        Enter(Hideout, 65);
    }

    void Open(DateTime at)
    {
        _at = at;
        _lines.Add((_at, $"{Stamp()} ***** LOG FILE OPENING *****"));
    }

    void LevelUp(Exile exile)
    {
        exile.Level++;
        Say($": {exile.Name} ({(exile.Level >= 24 ? exile.Ascended : exile.Base)}) is now level {exile.Level}");
    }

    void Die(Exile exile) => Say($": {exile.Name} has been slain.");

    void Enter(string code, int level, long seed = 1)
    {
        Say($"Generating level {level} area \"{code}\" with seed {seed}", "DEBUG");
        Say($"[SCENE] Set Source [{AreaCatalog.Find(code).Name}]");
    }

    void Say(string text, string kind = "INFO") =>
        _lines.Add((_at, $"{Stamp()} {(_at - DateTime.UnixEpoch).Ticks / TimeSpan.TicksPerSecond % 1_000_000_000} 3ef23181 [{kind} Client 4242] {text}"));

    string Stamp() => _at.ToString(TimeFormat, CultureInfo.InvariantCulture);

    void Pass(int low, int high) => _at = _at.AddSeconds(_dice.Next(low, high + 1));

    long Seed() => _dice.NextInt64(1_000_000, 4_000_000_000);

    double Between(double low, double high) => low + (_dice.NextDouble() * (high - low));

    bool Chance(double share) => _dice.NextDouble() < share;

    sealed class Exile(string name, string @base, string ascended, double pace, double danger)
    {
        public string Name { get; } = name;
        public string Base { get; } = @base;
        public string Ascended { get; } = ascended;
        public double Pace { get; } = pace;
        public double Danger { get; } = danger;
        public int Level { get; set; } = 1;
        public int Step { get; set; }
    }
}
