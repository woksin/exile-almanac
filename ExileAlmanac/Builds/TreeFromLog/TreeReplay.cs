using ExileAlmanac.Builds.Listing;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Journal.Sessions.PassiveClicks;

namespace ExileAlmanac.Builds.TreeFromLog;

/// <summary>
/// Replays the clicks on the passive tree from the start of the class. A saved version is certain where a click is not, so
/// the replay goes on from what the version has. What does not fit is kept as a doubt, never dropped in silence.
/// </summary>
internal sealed class TreeReplay
{
    readonly Dictionary<int, Taken> _taken = [];
    readonly List<DoubtfulClick> _doubts = [];
    readonly List<LoggedTreeStep> _steps = [];
    readonly List<ClickedPassive> _picked = [];
    readonly List<ClickedPassive> _back = [];
    readonly int _start;
    int _clicks;

    TreeReplay(int start) => _start = start;

    /// <summary>Works out the tree of one character.</summary>
    /// <param name="character">The character.</param>
    /// <param name="visits">Every visit, oldest first.</param>
    /// <param name="sessions">The clicks of every session.</param>
    /// <param name="versions">The saved versions of every character.</param>
    /// <returns>The tree.</returns>
    internal static LoggedTree Of(string character, Visit[] visits, IEnumerable<SessionPassiveClicks> sessions, IEnumerable<BuildVersion> versions)
    {
        var levels = visits.Where(visit => visit.Character == character).SelectMany(visit => visit.Levels).OrderBy(level => level.At).ToArray();
        BuildVersion[] saved = [.. versions.Where(version => version.Character == character).OrderBy(version => version.UsedFrom).ThenBy(version => version.SavedAt)];
        var latest = saved.LastOrDefault();
        var called = levels.LastOrDefault()?.Class ?? latest?.Build.Class ?? string.Empty;
        var known = CharacterTree.Class(called) ?? CharacterTree.Class(latest?.Build.Class ?? string.Empty);
        var ascendancy = known is { } its && its.Class != called ? called : latest?.Build.Ascendancy ?? string.Empty;

        var bySession = visits.ToLookup(visit => visit.SessionId.Value);
        var clicks = sessions.SelectMany(session => session.Clicks.Select(click => (Session: session.Id.Value, Click: click, Visit: VisitAt([.. bySession[session.Id.Value]], click.At))))
            .Where(clicked => clicked.Visit?.Character == character).OrderBy(clicked => clicked.Click.At).ToArray();

        var replay = new TreeReplay(known?.Start ?? 0);
        var offTree = 0;
        var assumed = 0;
        var next = 0;
        foreach (var (session, click, visit) in clicks)
        {
            if (CharacterTree.Number(click.PassiveId) is not { } number)
            {
                offTree++;
                continue;
            }
            for (; next < saved.Length && saved[next].UsedFrom <= click.At; next++)
                replay.GoOnFrom(saved[next]);
            if (visit!.CharacterAssumed)
                assumed++;
            replay.Click(new(number, CharacterTree.Name(number), LevelAt(levels, click.At), click.At, session), click.TakenBack);
        }
        for (; next < saved.Length; next++)
            replay.GoOnFrom(saved[next]);
        replay.CloseStep();

        var standing = replay.Standing();
        if (known is not null)
            replay._doubts.AddRange(replay._taken.Values.Where(taken => !standing.Contains(taken.Passive.Id)).Select(taken => new DoubtfulClick(DoubtKind.NotJoined, taken.Click!)));
        var inLatest = latest is null ? [] : Spots(latest).Select(passive => passive.Id).ToHashSet();
        return new(
            character, known?.Class ?? string.Empty, ascendancy, replay._clicks, offTree, assumed, [.. replay._steps],
            [.. replay._taken.Values.Where(taken => taken.Click is not null && standing.Contains(taken.Passive.Id)).OrderBy(taken => taken.Order).Select(taken => taken.Click!)],
            [.. replay._doubts.OrderBy(doubt => doubt.Click.At)], latest?.Id.Value ?? Guid.Empty,
            latest is null ? [] : [.. standing.Except(inLatest)], latest is null ? [] : [.. inLatest.Except(standing)]);
    }

    static Visit? VisitAt(Visit[] visits, DateTimeOffset at) => visits.LastOrDefault(visit => visit.EnteredAt <= at) ?? visits.FirstOrDefault();

    // Before the first level the log tells of, the character was one level lower.
    static int LevelAt(LevelGained[] levels, DateTimeOffset at) =>
        levels.LastOrDefault(level => level.At <= at)?.Level ?? (levels.Length > 0 ? levels[0].Level - 1 : 0);

    static IEnumerable<AllocatedPassive> Spots(BuildVersion version) => version.Build.Passives
        .Select(passive => CharacterTree.Spot(passive.Id) is { } spot ? passive with { Id = spot } : null).OfType<AllocatedPassive>().DistinctBy(passive => passive.Id);

    void Click(ClickedPassive click, bool takenBack)
    {
        if ((_picked.FirstOrDefault() ?? _back.FirstOrDefault()) is { } earlier && (earlier.Level != click.Level || earlier.SessionId != click.SessionId))
            CloseStep();
        _clicks++;
        (takenBack ? _back : _picked).Add(click);
        if (takenBack)
        {
            if (!_taken.Remove(click.Passive))
                _doubts.Add(new(DoubtKind.NeverPicked, click));
            return;
        }

        if (_taken.TryGetValue(click.Passive, out var before))
            _doubts.Add(new(DoubtKind.PickedAgain, before.Click ?? click));
        _taken[click.Passive] = new(new(click.Passive, 0), click, false, _clicks);
    }

    void GoOnFrom(BuildVersion version)
    {
        CloseStep();
        var has = Spots(version).ToDictionary(passive => passive.Id);
        foreach (var gone in _taken.Values.Where(taken => !has.ContainsKey(taken.Passive.Id)).ToArray())
        {
            _taken.Remove(gone.Passive.Id);
            if (gone.Click is not null)
                _doubts.Add(new(DoubtKind.NotInVersion, gone.Click));
        }
        foreach (var passive in has.Values)
            _taken[passive.Id] = _taken.TryGetValue(passive.Id, out var taken) ? taken with { Passive = passive, Certain = true } : new(passive, null, true, 0);
        AddStep(version.UsedFrom, version.Build.Level, Guid.Empty, version.Id.Value);
    }

    void CloseStep()
    {
        if (_picked.Concat(_back).MaxBy(click => click.At) is not { } last)
            return;
        AddStep(last.At, last.Level, last.SessionId, Guid.Empty);
        _picked.Clear();
        _back.Clear();
    }

    void AddStep(DateTimeOffset at, int level, Guid session, Guid version)
    {
        var standing = Standing();
        _steps.Add(new(at, level, session, version, [.. _picked], [.. _back], [.. _taken.Values.Select(taken => taken.Passive).Where(passive => standing.Contains(passive.Id))]));
    }

    // Some keystones and jewels let passives hang loose, so what a saved version has is left in peace.
    HashSet<int> Standing()
    {
        var all = _taken.Keys.ToHashSet();
        return _start == 0 ? all : [.. CharacterTree.Reached(all, _start), .. _taken.Values.Where(taken => taken.Certain).Select(taken => taken.Passive.Id)];
    }

    sealed record Taken(AllocatedPassive Passive, ClickedPassive? Click, bool Certain, int Order);
}
