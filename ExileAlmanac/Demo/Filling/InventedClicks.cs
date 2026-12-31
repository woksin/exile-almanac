using System.Text.RegularExpressions;
using ExileAlmanac.Builds.Playing;
using ExileAlmanac.Builds.TreeFromLog;

namespace ExileAlmanac.Demo.Filling;

/// <summary>
/// Adds the clicks on the passive tree to an invented log, right after the level that gave the point. They lead to the
/// builds the demo saves. Nothing here rolls the dice, so the rest of the log is as it was before there were clicks.
/// </summary>
internal static partial class InventedClicks
{
    const int LevelOfABranch = 4;
    const int LevelOfACancelledPlan = 41;
    static readonly Dictionary<int, (string Id, string Name)> _passives = PlannerCatalog.Passives.ToDictionary(passive => passive.Number, passive => (passive.Id, passive.Name));

    internal static IEnumerable<string> AddTo(string[] lines)
    {
        var levels = lines.Select(line => LevelLine().Match(line)).ToArray();
        var final = levels.Where(level => level.Groups["name"].Value == InventedLog.Second).Select(Level).LastOrDefault();
        int[]? walk = null;
        for (var index = 0; index < lines.Length; index++)
        {
            yield return lines[index];
            var line = levels[index];
            if (!line.Success)
                continue;

            var level = Level(line);
            var clicks = line.Groups["name"].Value == InventedLog.Second
                ? OfTheSavedBuild(level, final)
                : (walk ??= Walk(line.Groups["class"].Value)).Skip(level - 2).Take(1).Select(number => (false, number));
            foreach (var (takenBack, number) in clicks)
                yield return $"{line.Groups["head"].Value}Successfully {(takenBack ? "un" : string.Empty)}allocated passive skill id: {_passives[number].Id}, name: {_passives[number].Name}";
        }
    }

    static int Level(Match line) => int.Parse(line.Groups["level"].ValueSpan, System.Globalization.CultureInfo.InvariantCulture);

    // At every level this comes to what InventedBuild.Passives gives for it.
    static IEnumerable<(bool TakenBack, int Number)> OfTheSavedBuild(int level, int final)
    {
        var branch = InventedBuild.GivenUp;
        var afterBranch = LevelOfABranch + branch.Length;
        yield return (false, level < LevelOfABranch ? InventedBuild.Route[level - 2] : level < afterBranch ? branch[level - LevelOfABranch] : InventedBuild.Route[level - 2 - branch.Length]);

        // Looked one further ahead, cancelled it, and picked it again at the next level.
        if (level == LevelOfACancelledPlan && final > level)
            yield return (false, InventedBuild.Route[level - 1 - branch.Length]);

        if (level is 25 or 40)
        {
            foreach (var number in InventedBuild.Ascended(2).Skip(level == 25 ? 0 : 2).Take(2))
                yield return (false, number);
        }

        if (level == final && level >= afterBranch)
        {
            foreach (var number in branch.Reverse())
                yield return (true, number);
            foreach (var number in InventedBuild.TakenInstead)
                yield return (false, number);
        }
    }

    /// <summary>Walks from the start of a class to the nearest notables, one passive at a time.</summary>
    static int[] Walk(string @class)
    {
        if (CharacterTree.Class(@class) is not { } its)
            return [];
        var from = new Dictionary<int, int>();
        var near = new List<int>();
        var next = new Queue<int>([its.Start]);
        while (next.TryDequeue(out var at) && near.Count < 400)
        {
            foreach (var to in CharacterTree.Neighbours(at).Where(to => CharacterTree.Spot(to) == to && from.TryAdd(to, at)))
            {
                near.Add(to);
                next.Enqueue(to);
            }
        }

        var walked = new List<int>();
        foreach (var goal in near.Where(number => PlannerCatalog.IsNotable(number)))
        {
            var way = new Stack<int>();
            for (var at = goal; at != its.Start && !walked.Contains(at); at = from[at])
                way.Push(at);
            walked.AddRange(way);
        }
        return [.. walked];
    }

    [GeneratedRegex(@"^(?<head>.{20,80}?\] ): (?<name>\S+) \((?<class>[A-Za-z ]+)\) is now level (?<level>\d+)$")]
    private static partial Regex LevelLine();
}
