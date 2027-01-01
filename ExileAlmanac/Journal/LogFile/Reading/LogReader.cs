using System.Globalization;
using System.Text.RegularExpressions;
using ExileAlmanac.Journal.Sessions.PassiveClicks;
using ExileAlmanac.Journal.Sessions.Recording;

namespace ExileAlmanac.Journal.LogFile.Reading;

/// <summary>A session as read from the log, before anything is recorded.</summary>
/// <param name="StartedAt">When it started.</param>
/// <param name="LastSeenAt">The time of its last line of any kind.</param>
/// <param name="Entries">What happened.</param>
/// <param name="IsLast">Whether the log ends inside this session, so it may still be running.</param>
public record LoggedSession(DateTimeOffset StartedAt, DateTimeOffset LastSeenAt, IReadOnlyList<PlayEntry> Entries, bool IsLast)
{
    /// <summary>Gets the clicks on the passive tree.</summary>
    public IReadOnlyList<PassiveClick> PassiveClicks { get; init; } = [];
}

/// <summary>A name the log mentions, which may be the player's or a party member's.</summary>
/// <param name="Name">The name.</param>
/// <param name="Class">The last class seen with it, or empty.</param>
/// <param name="Level">The last level seen with it, or 0.</param>
/// <param name="Mentions">How many level-ups, deaths and rewards name it.</param>
/// <param name="LastSeenAt">When it was last mentioned.</param>
public record MentionedName(string Name, string Class, int Level, int Mentions, DateTimeOffset LastSeenAt);

/// <summary>
/// Reads the game's <c>Client.txt</c> a line at a time and keeps only area loads, level-ups, deaths, permanent
/// rewards and clicks on the passive tree. Chat is never kept. Some announcements are read in the client’s language.
/// </summary>
/// <param name="zone">The game machine's time zone; the log writes local times without an offset.</param>
/// <param name="learnedDeath">The death wording the player taught, if any.</param>
public partial class LogReader(TimeZoneInfo zone, string? learnedDeath = null)
{
    /// <summary>A pause this long starts a new session, even when the game kept running.</summary>
    public static readonly TimeSpan LongestPause = TimeSpan.FromMinutes(45);

    readonly Lock _reading = new();
    readonly List<OpenSession> _sessions = [];
    readonly Dictionary<string, MentionedName> _names = new(StringComparer.Ordinal);
    readonly LogDiagnostics _diagnostics = new();
    readonly DeathNotices _deathNotices = new(learnedDeath);
    DateTimeOffset _lastActivity;

    /// <summary>Gets the names mentioned so far, most mentioned first.</summary>
    public IReadOnlyList<MentionedName> Names
    {
        get { lock (_reading) return [.. _names.Values.OrderByDescending(name => name.Mentions)]; }
    }

    /// <summary>Gets the sessions read so far that have at least one entry, oldest first.</summary>
    public IReadOnlyList<LoggedSession> Sessions
    {
        get
        {
            lock (_reading)
                return [.. _sessions.Where(session => session.Entries.Count > 0)
                    .Select(session => new LoggedSession(session.StartedAt, session.LastSeenAt, [.. session.Entries], session == _sessions[^1]) { PassiveClicks = [.. session.PassiveClicks] })];
        }
    }

    /// <summary>Gets a check of what this file has said so far.</summary>
    public LogCheck Check => CheckIncluding([]);

    internal (string Wording, DeathNotice Notice)[] DeathCandidates(HashSet<string> own)
    {
        lock (_reading)
            return [.. _deathNotices.Candidates(_names.Values.Where(name => name.Level > 0).Select(name => name.Name), own)];
    }

    internal DeathNotice[] RecognisedDeaths(string wording, HashSet<string> own)
    {
        lock (_reading)
            return [.. _deathNotices.WithWording(wording, own)];
    }

    internal LogCheck CheckIncluding(IEnumerable<DeathNotice> deaths)
    {
        lock (_reading)
            return _diagnostics.Snapshot(deaths);
    }

    /// <summary>Reads one line. Lines that do not matter are ignored.</summary>
    /// <param name="line">The line, without its line break.</param>
    public void Read(string line)
    {
        lock (_reading)
            ReadLine(line);
    }

    void ReadLine(string line)
    {
        if (line.Length < 20 || !TryReadTime(line, out var at))
            return;

        if (line.AsSpan(20).StartsWith("***** LOG FILE OPENING", StringComparison.Ordinal))
        {
            _diagnostics.Seen(LogLineKind.Opening, at);
            _sessions.Add(new(at));
            _lastActivity = at;
            return;
        }

        if (Parse(line, at) is { } entry)
        {
            // Menus and time away write no entries, so the pause is measured between entries.
            if (_sessions.Count == 0 || (_sessions[^1].Entries.Count > 0 && at - _lastActivity > LongestPause))
                _sessions.Add(new(at));
            _lastActivity = at;
            _sessions[^1].Entries.Add(entry);
            if (entry.Kind == PlayEntryKind.Area)
                _sessions[^1].AreaCode = entry.Subject;
            _sessions[^1].LastSeenAt = at;
            return;
        }

        // A click must not start or stretch a session: sessions are known by when they start, so logs read before would be recorded twice.
        if (_sessions.Count > 0 && ParseClick(line, at) is { } click)
            _sessions[^1].PassiveClicks.Add(click);

        // Keep the last visit open while the game is in use, but do not count a night left idle in town.
        if (_sessions.Count > 0 && at - _lastActivity <= LongestPause && at > _sessions[^1].LastSeenAt)
            _sessions[^1].LastSeenAt = at;
    }

    static int Number(Group group) => int.Parse(group.ValueSpan, CultureInfo.InvariantCulture);

    [GeneratedRegex("""^Generating level (\d{1,3}) area "([A-Za-z0-9_]{1,100})" with seed (\d+)""")]
    private static partial Regex GeneratedArea();

    [GeneratedRegex(@"^: (\S{1,64}) has been slain\.$")]
    private static partial Regex Slain();

    [GeneratedRegex(@"^: You have received (.{1,200}?)\.$")]
    private static partial Regex OwnReward();

    [GeneratedRegex(@"^: (\S{1,64}) has received (.{1,200}?)\.$")]
    private static partial Regex NamedReward();

    // The wrapper is English in every client language and the name is translated. The shape is confirmed by several public tools:
    // github.com/Blitzritze/poe2-armory (_app/tree_log.py) and github.com/26wv/poe2-core (docs/research/client-log.md).
    [GeneratedRegex(@"^Successfully (un)?allocated passive skill id: ([^\s,]{1,100}), name: ?(.{0,200})$")]
    private static partial Regex ClickedPassive();

    PassiveClick? ParseClick(string line, DateTimeOffset at)
    {
        var end = line.IndexOf("] ", StringComparison.Ordinal);
        if (end < 20 || !line.AsSpan(end + 2).StartsWith("Successfully ", StringComparison.Ordinal)
            || ClickedPassive().Match(line[(end + 2)..].TrimEnd()) is not { Success: true } match)
        {
            return null;
        }
        var takenBack = match.Groups[1].Success;
        _diagnostics.Seen(takenBack ? LogLineKind.PassiveTakenBack : LogLineKind.PassivePicked, at);
        return new(takenBack, at, match.Groups[2].Value, match.Groups[3].Value);
    }

    bool TryReadTime(string line, out DateTimeOffset at)
    {
        at = default;
        if (!DateTime.TryParseExact(line.AsSpan(0, 19), "yyyy/MM/dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var local))
            return false;
        at = new(local, zone.GetUtcOffset(local));
        return true;
    }

    PlayEntry? Parse(string line, DateTimeOffset at)
    {
        // Only lines the client itself wrote count. Chat has a sender or channel before the colon, so it cannot match.
        var end = line.IndexOf("] ", StringComparison.Ordinal);
        if (end < 20)
            return null;
        var text = line.AsSpan(end + 2).TrimEnd();

        if (text.StartsWith("Generating", StringComparison.Ordinal) && GeneratedArea().Match(text.ToString()) is { Success: true } area)
        {
            var code = area.Groups[2].Value;
            _diagnostics.SeenArea(code, at);
            return new(
                PlayEntryKind.Area, at, code, Number: Number(area.Groups[1]),
                Instance: long.TryParse(area.Groups[3].ValueSpan, out var seed) ? seed : 0);
        }

        var header = line.AsSpan(19, end - 19);
        if (LogDiagnostics.IsSystemNotice(text) && LogDiagnostics.IsClientHeader(header))
        {
            if (ParseNotice(text.ToString(), at) is { } notice)
                return notice;
            if (_sessions.Count > 0)
                _deathNotices.Read(text, at, _sessions[^1].StartedAt, _sessions[^1].AreaCode);
        }

        _diagnostics.Unmatched(header, text, at);
        return null;
    }

    PlayEntry? ParseNotice(string text, DateTimeOffset at)
    {
        if (LevelNotice.Read(text) is { } level)
        {
            _diagnostics.SeenLevel(level.Localized, at);
            Mention(level.Name, at, level.Class, level.Level);
            return new(PlayEntryKind.Level, at, level.Name, level.Class, level.Level);
        }
        if (Slain().Match(text) is { Success: true } slain)
        {
            _diagnostics.Seen(LogLineKind.Death, at);
            Mention(slain.Groups[1].Value, at);
            return new(PlayEntryKind.Death, at, slain.Groups[1].Value);
        }
        if (OwnReward().Match(text) is { Success: true } own)
        {
            _diagnostics.Seen(LogLineKind.Reward, at);
            return new(PlayEntryKind.Reward, at, string.Empty, own.Groups[1].Value);
        }
        if (NamedReward().Match(text) is { Success: true } named)
        {
            _diagnostics.Seen(LogLineKind.Reward, at);
            Mention(named.Groups[1].Value, at);
            return new(PlayEntryKind.Reward, at, named.Groups[1].Value, named.Groups[2].Value);
        }
        return null;
    }

    void Mention(string name, DateTimeOffset at, string? @class = null, int? level = null)
    {
        var known = _names.GetValueOrDefault(name) ?? new(name, string.Empty, 0, 0, at);
        _names[name] = known with { Class = @class ?? known.Class, Level = level ?? known.Level, Mentions = known.Mentions + 1, LastSeenAt = at };
    }

    sealed class OpenSession(DateTimeOffset startedAt)
    {
        public DateTimeOffset StartedAt { get; } = startedAt;
        public DateTimeOffset LastSeenAt { get; set; } = startedAt;
        public List<PlayEntry> Entries { get; } = [];
        public List<PassiveClick> PassiveClicks { get; } = [];
        public string AreaCode { get; set; } = string.Empty;
    }
}
