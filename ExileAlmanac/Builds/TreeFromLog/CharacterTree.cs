using System.Collections.Frozen;
using System.Text.Json;
using ExileAlmanac.Builds.Playing;

namespace ExileAlmanac.Builds.TreeFromLog;

/// <summary>What the bundled passive tree says about which passives hang together. See docs/passive-tree.md for its source.</summary>
internal static class CharacterTree
{
    const int StartKind = 4;
    static readonly FrozenDictionary<int, int[]> _neighbours;
    static readonly FrozenDictionary<int, int> _drawnAs;
    static readonly FrozenDictionary<string, (string Class, int Start)> _starts;
    static readonly FrozenDictionary<string, int> _numbers;
    static readonly FrozenDictionary<int, string> _names = PlannerCatalog.Passives.ToFrozenDictionary(passive => passive.Number, passive => passive.Name);
    static readonly FrozenSet<int> _allStarts;
    static readonly int[] _ascendancyStarts;
    static readonly FrozenSet<int> _mainPassives;

    static CharacterTree()
    {
        using var stream = typeof(CharacterTree).Assembly.GetManifestResourceStream("ExileAlmanac.Builds.Data.passive-tree.json")!;
        using var tree = JsonDocument.Parse(stream);
        var nodes = tree.RootElement.GetProperty("nodes").EnumerateArray()
            .Select(node => (Number: node[0].GetInt32(), IsStart: node[3].GetInt32() == StartKind, IsAscendancy: node[6].ValueKind == JsonValueKind.String)).ToArray();
        _neighbours = tree.RootElement.GetProperty("links").EnumerateArray()
            .Select(link => (From: nodes[link[0].GetInt32()].Number, To: nodes[link[1].GetInt32()].Number))
            .SelectMany(link => new[] { link, (From: link.To, To: link.From) })
            .GroupBy(link => link.From, link => link.To).ToFrozenDictionary(group => group.Key, group => group.ToArray());
        _mainPassives = nodes.Where(node => !node.IsStart && !node.IsAscendancy).Select(node => node.Number).ToFrozenSet();
        _allStarts = nodes.Where(node => node.IsStart).Select(node => node.Number).ToFrozenSet();
        _ascendancyStarts = [.. nodes.Where(node => node.IsStart && node.IsAscendancy).Select(node => node.Number)];

        var drawnAs = nodes.ToDictionary(node => node.Number, node => node.Number);
        var starts = new Dictionary<string, (string, int)>(StringComparer.Ordinal);
        foreach (var entry in tree.RootElement.GetProperty("classes").EnumerateObject())
        {
            var start = (entry.Name, entry.Value.GetProperty("start").GetInt32());
            starts[entry.Name] = start;
            AddReplaced(entry.Value);
            foreach (var ascendancy in entry.Value.GetProperty("ascendancies").EnumerateObject())
            {
                starts[ascendancy.Name] = start;
                AddReplaced(ascendancy.Value);
            }
        }
        _starts = starts.ToFrozenDictionary(StringComparer.Ordinal);
        _drawnAs = drawnAs.ToFrozenDictionary();
        _numbers = PlannerCatalog.Passives.Where(passive => drawnAs.ContainsKey(passive.Number)).ToFrozenDictionary(passive => passive.Id, passive => drawnAs[passive.Number], StringComparer.Ordinal);

        void AddReplaced(JsonElement owner)
        {
            foreach (var replaced in owner.GetProperty("over").EnumerateObject())
                drawnAs[replaced.Value.GetInt32()] = int.Parse(replaced.Name, System.Globalization.CultureInfo.InvariantCulture);
        }
    }

    /// <summary>Finds the passive a log line names, or null when it is not on the character's tree, as for an atlas passive.</summary>
    internal static int? Number(string id) => _numbers.TryGetValue(id, out var number) && !_allStarts.Contains(number) ? number : null;

    /// <summary>Gives the one number for passives that share a spot, or null for a start or a passive of another patch.</summary>
    internal static int? Spot(int number) => _drawnAs.TryGetValue(number, out var spot) && !_allStarts.Contains(spot) ? spot : null;

    /// <summary>Counts ordinary points spent, and passives this edition of the tree cannot place.</summary>
    internal static (int Spent, int Unknown) Points(IEnumerable<AllocatedPassive> passives)
    {
        var bySet = new Dictionary<int, HashSet<int>>();
        var unknown = 0;
        foreach (var passive in passives)
        {
            if (!_drawnAs.TryGetValue(passive.Id, out var spot))
                unknown++;
            else if (_mainPassives.Contains(spot))
            {
                if (!bySet.TryGetValue(passive.WeaponSet, out var set))
                    bySet[passive.WeaponSet] = set = [];
                set.Add(spot);
            }
        }

        // PoB's Build.lua EstimatePlayerProgress charges only the most used weapon set.
        return ((bySet.GetValueOrDefault(0)?.Count ?? 0) + bySet.Where(set => set.Key != 0).Select(set => set.Value.Count).DefaultIfEmpty().Max(), unknown);
    }

    internal static string Name(int number) => _names.GetValueOrDefault(number, string.Empty);

    internal static int[] Neighbours(int number) => _neighbours.GetValueOrDefault(number, []);

    /// <summary>Finds the class behind a class or ascendancy name, and where it starts.</summary>
    internal static (string Class, int Start)? Class(string name) => _starts.TryGetValue(name, out var start) ? start : null;

    /// <summary>Picks out the passives that hang together with the start of the class or of an ascendancy. Those joined to nothing in the data always do.</summary>
    internal static HashSet<int> Reached(IReadOnlySet<int> taken, int start)
    {
        var reached = taken.Where(number => !_neighbours.ContainsKey(number)).ToHashSet();
        var next = new Queue<int>([start, .. _ascendancyStarts]);
        while (next.TryDequeue(out var from))
        {
            foreach (var to in Neighbours(from).Where(to => taken.Contains(to) && reached.Add(to)))
                next.Enqueue(to);
        }
        return reached;
    }
}
